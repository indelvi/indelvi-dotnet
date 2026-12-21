# Release data comes from the reviewed package pins and the validated archives.
Set-StrictMode -Version Latest

function Assert-ReleaseVersion {
  param([string] $Version)
  $parsed = $null
  if ($Version -cnotmatch '^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?\z' -or
      ![semver]::TryParse($Version, [ref] $parsed) -or $Version -cne $parsed.ToString()) {
    throw 'Specify a canonical package version without a tag prefix or build metadata.'
  }
}

function Assert-ReleaseTag {
  param([string] $Version, [string] $Commit)
  Assert-ReleaseVersion $Version
  $tag = "observations/v$Version"
  $target = git rev-parse --verify --quiet "refs/tags/$tag^{commit}"
  if ($LASTEXITCODE -or $target -cne $Commit) { throw "Tag $tag must point to $Commit." }
}

function Get-BaselineCommit {
  param([System.Xml.XmlElement] $Package)
  $version = $Package.GetAttribute('BaselineVersion')
  $commit = $Package.GetAttribute('BaselineCommit')
  if (!$version) {
    if ($commit) { throw "BaselineCommit requires BaselineVersion for $($Package.Include)." }
    return
  }

  Assert-ReleaseVersion $version
  $ref = "refs/tags/observations/v$version"
  if ($commit) {
    if ($commit -cnotmatch '^[0-9a-f]{40}$') { throw "Use a full source commit for $($Package.Include)." }
    $ref = $commit
  }
  $revision = git rev-parse --verify --quiet "$ref^{commit}"
  if ($LASTEXITCODE -or !$revision -or ($commit -and $revision -cne $commit)) {
    throw "Missing baseline $ref for $($Package.Include). Fetch the release tags and their full history."
  }
  return $revision
}

function Get-ReleasePackage {
  param([string] $Directory, [string] $Version, [string] $Commit)
  Assert-ReleaseVersion $Version
  $contract = [xml](Get-Content "$PSScriptRoot/../test/PackageConsumers/Directory.Packages.props" -Raw)
  $all = $contract.Project.ItemGroup.PackageVersion
  $selected = @($all | Where-Object { $_.Version -ceq $Version -and $_.GetAttribute('ReleaseCandidate') -eq 'true' })
  if (!$selected.Count) { throw "No packages selected for $Version." }
  $seen = @()
  foreach ($pin in $selected) {
    $id = $pin.Include
    Assert-CandidateVersion -Id $id -Version $Version -Baseline $pin.GetAttribute('BaselineVersion')
    $path = Join-Path $Directory "$id.$Version.nupkg"
    $archive = [System.IO.Compression.ZipFile]::OpenRead($path)
    try { $metadata = Read-PackageManifest $archive $id } finally { $archive.Dispose() }
    if ($metadata.id -cne $id -or $metadata.version -cne $Version -or $metadata.repository.commit -cne $Commit) {
      throw "Unexpected identity or source revision for $id."
    }
    if (!$metadata['releaseNotes'] -or [string]::IsNullOrWhiteSpace($metadata.releaseNotes)) {
      throw "Missing release notes for $id."
    }
    $required = @{}
    foreach ($dependency in $metadata.dependencies.group.dependency) {
      $name = $dependency.id
      if ($name -notlike 'Indelvi.*') { continue }
      if ($name -in $selected.Include) {
        if ($name -notin $seen -or $dependency.version -cne $Version) {
          throw "Select $name before $id in the consumer pins and check its version."
        }
      } else {
        $required[$name] = $dependency.version
      }
    }
    $seen += $id
    [pscustomobject]@{ Id = $id; Path = $path; Required = $required; Notes = $metadata.releaseNotes }
  }
}

function Get-ReleaseChecksum {
  param([string] $Directory, [array] $Packages)
  $expected = @('RELEASE-NOTES.md')
  foreach ($package in $Packages) {
    $name = [IO.Path]::GetFileName($package.Path)
    $expected += $name, [IO.Path]::ChangeExtension($name, 'snupkg')
  }
  $files = @(Get-ChildItem -LiteralPath $Directory -Force | Where-Object Name -CNE 'SHA256SUMS')
  if (Compare-Object $expected $files.Name -CaseSensitive) { throw 'Unexpected release artifact contents.' }
  foreach ($name in $expected) {
    $file = Get-Item -LiteralPath (Join-Path $Directory $name) -Force
    if ($file.PSIsContainer -or $file.LinkType) { throw "Expected a regular file for $name." }
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name"
  }
}

function Write-ReleaseBundle {
  param([string] $Directory, [string] $Version, [string] $Commit)
  $packages = @(Get-ReleasePackage -Directory $Directory -Version $Version -Commit $Commit)
  $notes = @("# Observations $Version", '', "Source commit $Commit", '',
             'Targets .NET 11. Restore from GitHub Packages.')
  foreach ($package in $packages) {
    $notes += '', "## $($package.Id) $Version", '', $package.Notes
  }
  $notes | Set-Content -LiteralPath "$Directory/RELEASE-NOTES.md" -Encoding utf8NoBOM
  $sums = Get-ReleaseChecksum $Directory $packages
  $sums | Set-Content -LiteralPath "$Directory/SHA256SUMS" -Encoding utf8NoBOM
  return (Get-FileHash -LiteralPath "$Directory/SHA256SUMS").Hash
}

function Read-ReleaseBundle {
  param([string] $Directory, [string] $Version, [string] $Commit, [string] $Digest)
  $list = Join-Path $Directory 'SHA256SUMS'
  if ((Get-FileHash -LiteralPath $list).Hash -cne $Digest) { throw 'Release checksum list differs from validation.' }
  $packages = @(Get-ReleasePackage -Directory $Directory -Version $Version -Commit $Commit)
  $sums = Get-ReleaseChecksum $Directory $packages
  if (Compare-Object $sums (Get-Content -LiteralPath $list) -CaseSensitive) {
    throw 'Release files differ from validation.'
  }
  return $packages
}

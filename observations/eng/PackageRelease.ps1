# The release rules in docs/versioning.md. Release data comes from the repository version, the reviewed package
# pins and the validated archives.
Set-StrictMode -Version Latest

# Any published version, including those from before the packages shared one.
function Assert-CanonicalVersion {
  param([string] $Version)
  $parsed = $null
  if ($Version -cnotmatch '^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?\z' -or
      ![semver]::TryParse($Version, [ref] $parsed) -or $Version -cne $parsed.ToString()) {
    throw 'Specify a canonical package version without a tag prefix or build metadata.'
  }
}

# A new release: Semantic Versioning 2.0.0 without build metadata. The only pre-release labels are preview.N
# and rc.N.
function Assert-ReleaseVersion {
  param([string] $Version)
  if ($Version -cnotmatch '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-(preview|rc)\.[1-9][0-9]*)?\z') {
    throw "Use MAJOR.MINOR.PATCH with an optional -preview.N or -rc.N label, not '$Version'."
  }
}

# Every package has the version in eng/Version.props.
function Get-RepositoryVersion {
  $props = [xml](Get-Content "$PSScriptRoot/../../eng/Version.props" -Raw)
  $version = $props.SelectSingleNode('/Project/PropertyGroup/IndelviVersion').InnerText
  Assert-ReleaseVersion $version
  return $version
}

function Assert-RepositoryVersion {
  param([string] $Version)
  Assert-ReleaseVersion $Version
  $repository = Get-RepositoryVersion
  if ($Version -cne $repository) { throw "The repository version is $repository, not $Version." }
}

# One tag marks each release of the whole repository. Releases before the packages shared a version
# had family tags, such as observations/v0.1.0.
function Get-ReleaseTag {
  param([string] $Version)
  return "v$Version"
}

function Assert-TagCommit {
  param([string] $Tag, [string] $Commit)
  $target = git rev-parse --verify --quiet "refs/tags/$Tag^{commit}"
  if ($LASTEXITCODE -or $target -cne $Commit) { throw "Tag $Tag must point to $Commit." }
}

function Assert-ReleaseTag {
  param([string] $Version, [string] $Commit)
  Assert-ReleaseVersion $Version
  Assert-TagCommit (Get-ReleaseTag $Version) $Commit
}

function Get-TagVersion {
  # A release tag is v<version>. Before 0.3.0-preview.1, each family had its own tags, <family>/v<version>.
  param([string] $Tag)
  $version = $null
  if ($Tag -cmatch '^(?:[a-z][a-z0-9-]*/)?v([0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z.-]+)?)\z' -and
      [semver]::TryParse($Matches[1], [ref] $version)) {
    return $version
  }
}

function Assert-VersionAdvance {
  param([string] $Version, [string[]] $Tags)
  $parsed = [semver] $Version
  foreach ($tag in $Tags) {
    $earlier = Get-TagVersion $tag
    if ($earlier -and $earlier -ge $parsed) { throw "$Version must advance past the earlier release $tag." }
  }
}

function Get-BaselineCommit {
  param([System.Xml.XmlElement] $Package)
  $version = $Package.GetAttribute('BaselineVersion')
  $commit = $Package.GetAttribute('BaselineCommit')
  if (!$version) {
    if ($commit) { throw "BaselineCommit requires BaselineVersion for $($Package.Include)." }
    return
  }

  Assert-CanonicalVersion $version
  $ref = "refs/tags/$(Get-ReleaseTag $version)"
  if ($commit) {
    if ($commit -cnotmatch '^([0-9a-f]{40}|[0-9a-f]{64})$') {
      throw "Use a full source commit for $($Package.Include)."
    }
    $ref = $commit
  }
  $revision = git rev-parse --verify --quiet "$ref^{commit}"
  if ($LASTEXITCODE -or !$revision -or ($commit -and $revision -cne $commit)) {
    throw "Missing baseline $ref for $($Package.Include). Fetch the release tags and their full history."
  }
  return $revision
}

# The consumer pins list every package in dependency order, each at the repository version.
function Get-PackagePin {
  param([xml] $Contract = (Get-Content "$PSScriptRoot/../test/PackageConsumers/Directory.Packages.props" -Raw))
  $pins = @($Contract.Project.ItemGroup.PackageVersion)
  foreach ($pin in $pins) {
    if ($pin.Include -notlike 'Indelvi.*' -or $pin.Version -cne '$(IndelviVersion)') {
      throw "Pin $($pin.Include) to the repository version, `$(IndelviVersion)."
    }
  }
  return $pins
}

function Get-ReleasePackage {
  param([string] $Directory, [string] $Version, [string] $Commit)
  Assert-RepositoryVersion $Version
  $pins = @(Get-PackagePin)
  $seen = @()
  foreach ($pin in $pins) {
    $id = $pin.Include
    Assert-CandidateVersion -Id $id -Version $Version -Baseline $pin.GetAttribute('BaselineVersion')
    $path = Join-Path $Directory "$id.$Version.nupkg"
    $archive = [System.IO.Compression.ZipFile]::OpenRead($path)
    try { $metadata = Read-PackageManifest $archive $id } finally { $archive.Dispose() }
    if ($metadata.id -cne $id -or $metadata.version -cne $Version -or $metadata.repository.commit -cne $Commit) {
      throw "Unexpected identity or source revision for $id."
    }
    # Every package's release notes link to the release's GitHub page.
    $notes = "See $($metadata.repository.url)/releases/tag/$(Get-ReleaseTag $Version) for the changes in this release."
    if (!$metadata['releaseNotes'] -or $metadata.releaseNotes -cne $notes) {
      throw "The release notes of $id must be: $notes"
    }
    # A release includes every package, so each Indelvi dependency ships in it, and is published first.
    foreach ($dependency in $metadata.dependencies.group.dependency) {
      $name = $dependency.id
      if ($name -notlike 'Indelvi.*') { continue }
      if ($name -notin $seen -or $dependency.version -cne $Version) {
        throw "Pin $name before $id and check its version."
      }
    }
    $seen += $id
    [pscustomobject]@{ Id = $id; Path = $path; Notes = $metadata.releaseNotes }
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
  $notes = @("# Indelvi $Version", '', "Source commit $Commit", '',
             "Targets .NET 11. Restore from $((Get-PackageFeed).Source).", '', $packages[0].Notes, '')
  foreach ($package in $packages) { $notes += "- $($package.Id)" }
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

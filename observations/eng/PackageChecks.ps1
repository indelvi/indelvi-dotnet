# Release rules shared by the package validator, the publish script and their negative tests.
Set-StrictMode -Version Latest

function ConvertTo-PackageIdentity {
  param([string] $Version)
  # NuGet pads missing components, drops a zero fourth component and ignores build metadata.
  # Preserve the complete prerelease label, including its hyphens and numeric identifiers.
  $parts = $Version.Trim().Split('+', 2)[0].Split('-', 2)
  if ($parts[0] -notmatch '^[0-9]+(\.[0-9]+){0,3}$') { throw "Invalid package version '$Version'." }
  $numbers = [int[]]::new(4)
  ([int[]]$parts[0].Split('.')).CopyTo($numbers, 0)
  $identity = $numbers[0..2] -join '.'
  if ($numbers[3] -gt 0) { $identity += ".$($numbers[3])" }
  if ($parts.Length -eq 2) { $identity += "-$($parts[1])" }
  return $identity
}

function Assert-CandidateVersion {
  param([string] $Id, [string] $Version, [string] $Baseline, [string[]] $Tags, [string[]] $Published)
  $identity = ConvertTo-PackageIdentity $Version
  foreach ($entry in $Published) {
    if ($entry -notmatch '^[^/\s]+/[^/\s]+$') { throw "Expected PackageId/Version in the package inventory." }
    $name, $publishedVersion = $entry.Split('/')
    if ($name -eq $Id -and (ConvertTo-PackageIdentity $publishedVersion) -eq $identity) {
      throw "$Id $identity is already in the supplied package inventory."
    }
  }
  # Releases before the packages shared a version have family tags. They also block their versions.
  foreach ($tag in $Tags) {
    if ($tag -match '^(observations/)?v([0-9].*)$' -and (ConvertTo-PackageIdentity $Matches[2]) -eq $identity) {
      throw "$Id $Version already has a release tag."
    }
  }
  if ($Baseline) {
    # NuGet permits a nonzero fourth component. Compare it before SemVer prerelease labels.
    $candidate = $identity.ToLowerInvariant().Split('-', 2)
    $previous = (ConvertTo-PackageIdentity $Baseline).ToLowerInvariant().Split('-', 2)
    $order = ([version]$candidate[0]).CompareTo([version]$previous[0])
    if ($order -eq 0) {
      $candidate[0] = $previous[0] = '0.0.0'
      $order = ([semver]($candidate -join '-')).CompareTo([semver]($previous -join '-'))
    }
    if ($order -le 0) { throw "$Id $Version must advance past the baseline $Baseline." }
  }
}

function Assert-ArchiveEntry {
  param([System.IO.Compression.ZipArchive] $Archive, [string] $Name)
  $entries = @($Archive.Entries | Where-Object FullName -CEQ $Name)
  if ($entries.Count -ne 1 -or $entries[0].Length -eq 0) {
    throw "Expected a single nonempty $Name in the package."
  }
}

function Assert-PackageManifest {
  param($Metadata, [string] $Id, [hashtable] $Versions, [string[]] $Dependencies, [string] $Commit)
  if ($Metadata.id -cne $Id -or $Metadata.version -cne $Versions[$Id]) {
    throw "Unexpected package identity for $Id."
  }
  if ($Metadata.authors -cne 'Indelvi' -or $Metadata.license.type -ne 'expression' -or
      $Metadata.license.InnerText -cne 'MIT' -or $Metadata.readme -cne 'README.md' -or
      [string]::IsNullOrWhiteSpace($Metadata.description) -or $Metadata.description -eq 'Package Description') {
    throw "Incomplete package metadata for $Id."
  }
  $props = [xml](Get-Content "$PSScriptRoot/../../Directory.Build.props" -Raw)
  $repository = $props.SelectSingleNode('/Project/PropertyGroup/RepositoryUrl').InnerText
  if ($Metadata.repository.type -ne 'git' -or $Metadata.repository.commit -ne $Commit -or
      $Metadata.repository.url -ne $repository -or
      $Metadata.projectUrl -ne $Metadata.repository.url) {
    throw "Unexpected repository or source revision for $Id."
  }

  $groups = @($Metadata.dependencies.group)
  if ($groups.Count -ne 1 -or $groups[0].targetFramework -ne 'net11.0') {
    throw "$Id must declare one net11.0 dependency group."
  }
  $actual = @($groups[0].dependency)
  if (Compare-Object $Dependencies $actual.id -CaseSensitive) {
    throw "Unexpected dependencies for $Id. Found $($actual.id -join ', ')."
  }
  foreach ($dependency in $actual) {
    $name = $dependency.id
    if ($dependency.version -cne $Versions[$name]) {
      throw "$Id requires $name $($dependency.version). Expected $($Versions[$name])."
    }
    if ($Metadata.version -notmatch '-' -and $dependency.version -match '-') {
      throw "Stable package $Id depends on prerelease package $name."
    }
  }
}

function Get-PackageEntry {
  # Hash what a package delivers. Leave out the packaging parts that change each time a package is packed, and
  # a repository signature that a feed may add.
  param([IO.Stream] $Stream, [string] $Name)
  try {
    $archive = [IO.Compression.ZipArchive]::new($Stream, [IO.Compression.ZipArchiveMode]::Read, $true)
  } catch {
    throw "Cannot read $Name as a package. $($_.Exception.Message)"
  }
  try {
    foreach ($entry in $archive.Entries | Sort-Object FullName -CaseSensitive) {
      if ($entry.FullName -cin @('_rels/.rels', '[Content_Types].xml', '.signature.p7s') -or
          $entry.FullName -cmatch '^package/services/metadata/core-properties/[^/]+\.psmdcp\z') { continue }
      $content = $entry.Open()
      try { $hash = (Get-FileHash -InputStream $content -Algorithm SHA256).Hash } finally { $content.Dispose() }
      "$hash  $($entry.FullName)"
    }
  } finally { $archive.Dispose() }
}

function Test-SamePackage {
  param([IO.Stream] $Stream, [string] $Name, [string] $Path)
  $other = @(Get-PackageEntry $Stream $Name)
  $file = [IO.File]::OpenRead($Path)
  try { $local = @(Get-PackageEntry $file $Path) } finally { $file.Dispose() }
  return $other.Count -gt 0 -and !(Compare-Object $local $other -CaseSensitive -SyncWindow 0)
}

function Read-PackageManifest {
  param([System.IO.Compression.ZipArchive] $Package, [string] $Id)
  $reader = [System.IO.StreamReader]::new($Package.GetEntry("$Id.nuspec").Open())
  try { $spec = [xml]$reader.ReadToEnd() } finally { $reader.Dispose() }
  return $spec.package.metadata
}

function Assert-Package {
  param([string] $Directory, [string] $Id, [hashtable] $Versions, [string[]] $Dependencies, [string] $Commit)
  $path = Join-Path $Directory "$Id.$($Versions[$Id])"
  $package = [System.IO.Compression.ZipFile]::OpenRead("$path.nupkg")
  try {
    foreach ($name in @("$Id.nuspec", 'LICENSE', 'README.md', "lib/net11.0/$Id.dll", "lib/net11.0/$Id.xml")) {
      Assert-ArchiveEntry $package $name
    }
    # These packages contain data whose license requires a notice.
    if ($Id -cin @('Indelvi.Speech')) { Assert-ArchiveEntry $package 'THIRD-PARTY-NOTICES.txt' }
    $dlls = @($package.Entries | Where-Object Name -Like '*.dll')
    if ($dlls.Count -ne 1) { throw "Unexpected assemblies in $Id." }
    $metadata = Read-PackageManifest $package $Id
    Assert-PackageManifest -Metadata $metadata -Id $Id -Versions $Versions -Dependencies $Dependencies -Commit $Commit
  } finally {
    $package.Dispose()
  }

  $symbols = [System.IO.Compression.ZipFile]::OpenRead("$path.snupkg")
  try { Assert-ArchiveEntry $symbols "lib/net11.0/$Id.pdb" } finally { $symbols.Dispose() }
}

# The Indelvi packages that each consumer restores, a pattern for the packages it must not, and whether it runs as a
# trimmed executable.
function Get-ConsumerContract {
  return @{
    'Recording.Tests' = @{
      Packages = 'Indelvi.Observations.Abstractions', 'Indelvi.Observations'
      Forbidden = '^(FSharp\.Core|Microsoft\.EntityFrameworkCore|Axiotypic\.(Observations|Measurements|Numerics))'
      Trimmed = $true
    }
    'Exchange.Tests' = @{
      Packages = 'Indelvi.Observations.Abstractions', 'Indelvi.Observations', 'Indelvi.Observations.Exchange'
      Forbidden = '^(FSharp\.Core|Microsoft\.EntityFrameworkCore|Axiotypic\.(Measurements\.)?Numerics)'
      Trimmed = $true
    }
    'Analysis.Tests' = @{
      Packages = 'Indelvi.Observations.Abstractions', 'Indelvi.Observations', 'Indelvi.Observations.Exchange',
        'Indelvi.Observations.Numerics'
      Forbidden = '^Microsoft\.EntityFrameworkCore'
      Trimmed = $false
    }
    'Persistence.Tests' = @{
      Packages = 'Indelvi.Observations.Abstractions', 'Indelvi.Observations.EntityFrameworkCore', 'Indelvi.Speech',
        'Indelvi.Speech.EntityFrameworkCore'
      Forbidden = '^(FSharp\.Core|Axiotypic\.(Observations|Measurements|Numerics))'
      Trimmed = $false
    }
    'Speech.Tests' = @{
      Packages = 'Indelvi.Observations.Abstractions', 'Indelvi.Speech'
      Forbidden = '^(FSharp\.Core|Microsoft\.EntityFrameworkCore|Axiotypic\.(Observations|Measurements|Numerics))'
      Trimmed = $true
    }
    'Language.Tests' = @{
      Packages = 'Indelvi.Observations.Abstractions', 'Indelvi.Observations', 'Indelvi.Speech', 'Indelvi.Language',
        'Indelvi.Language.Observations'
      Forbidden = '^(FSharp\.Core|Microsoft\.EntityFrameworkCore|Axiotypic\.(Observations|Measurements|Numerics))'
      Trimmed = $true
    }
  }
}

# The other consumers can restore every package between them, so a missing one would go unnoticed.
function Assert-ConsumerSet {
  param([string[]] $Found)
  $difference = @(Compare-Object @((Get-ConsumerContract).Keys) @($Found) | ForEach-Object {
      $_.SideIndicator -eq '<=' ? "missing $($_.InputObject)" : "unknown $($_.InputObject)"
    })
  if ($difference) { throw "The consumers do not match their contracts: $($difference -join ', ')." }
}

function Assert-ConsumerGraph {
  param([hashtable] $Libraries, [string] $Consumer, [hashtable] $Versions)
  $names = foreach ($entry in $Libraries.GetEnumerator()) {
    if ($entry.Value.type -ne 'package') { throw "$Consumer has a non-package reference $($entry.Key)." }
    $name, $version = $entry.Key.Split('/')
    if ($name -like 'Indelvi.*' -and $version -cne $Versions[$name]) {
      throw "$Consumer resolved unexpected package $($entry.Key)."
    }
    $name
  }

  $contract = (Get-ConsumerContract)[$Consumer]
  $indelvi = @($names -like 'Indelvi.*')
  if (($names -match $contract.Forbidden) -or (Compare-Object $contract.Packages $indelvi)) {
    throw "Unexpected dependency graph for $Consumer. Found $($names -join ', ')."
  }
}

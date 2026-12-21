# Release rules shared by the package validator and its negative tests.
Set-StrictMode -Version Latest

function Assert-CandidateVersion {
  param([string] $Id, [string] $Version, [string] $Baseline, [string[]] $Tags, [string[]] $Published)
  # NuGet identities exclude SemVer build metadata.
  $identity = $Version.Split('+')[0]
  foreach ($entry in $Published) {
    if ($entry -notmatch '^[^/\s]+/[^/\s]+$') { throw "Expected PackageId/Version in the package inventory." }
    if ($entry.Split('+')[0] -eq "$Id/$identity") {
      throw "$Id $identity is already in the supplied package inventory."
    }
  }
  if ($Tags -contains "observations/v$identity") {
    throw "$Id $Version already has a release tag."
  }
  if ($Baseline -and [semver]$Version -le [semver]$Baseline) {
    throw "$Id $Version must advance past the baseline $Baseline."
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

  $expected = @('Indelvi.Observations.Abstractions')
  switch ($Consumer) {
    'Recording.Tests' {
      $expected += 'Indelvi.Observations'
      $forbidden = '^(FSharp\.Core|Microsoft\.EntityFrameworkCore|Axiotypic\.(Measurements\.)?Numerics)'
    }
    'Analysis.Tests' {
      $expected += 'Indelvi.Observations', 'Indelvi.Observations.Numerics'
      $forbidden = '^Microsoft\.EntityFrameworkCore'
    }
    'Persistence.Tests' {
      $expected += 'Indelvi.Observations.EntityFrameworkCore'
      $forbidden = '^(FSharp\.Core|Axiotypic\.(Observations|Measurements|Numerics))'
    }
    default { throw "Unknown consumer $Consumer." }
  }
  $indelvi = @($names -like 'Indelvi.*')
  if (($names -match $forbidden) -or (Compare-Object $expected $indelvi)) {
    throw "Unexpected dependency graph for $Consumer. Found $($names -join ', ')."
  }
}

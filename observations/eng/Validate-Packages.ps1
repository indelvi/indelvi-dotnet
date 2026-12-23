#Requires -Version 7.2
# Build and exercise release packages locally. This script never contacts a publishing endpoint.
[CmdletBinding()]
param(
  [switch] $Offline,
  [switch] $CheckOnly,
  [string] $ReleaseVersion,
  # Optional additional registry identities in PackageId/Version form, including releases without a tag.
  [string[]] $Published = @()
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/PackageChecks.ps1"
. "$PSScriptRoot/PackageConsumers.ps1"
. "$PSScriptRoot/PackageRelease.ps1"
. "$PSScriptRoot/PackageFeed.ps1"

Push-Location "$PSScriptRoot/../.."
try {
  $root = $PWD.Path
  $commit = git rev-parse HEAD
  if ($LASTEXITCODE) { throw 'Run validation in a Git checkout.' }
  $tags = @(git tag --list 'v*' 'observations/v*')
  if ($LASTEXITCODE) { throw 'Cannot read release tags.' }
  $version = Get-RepositoryVersion
  $tag = Get-ReleaseTag $version
  $packages = @(Get-PackagePin)
  $central = [xml](Get-Content 'Directory.Packages.props' -Raw)
  $properties = @{}
  foreach ($property in $central.SelectNodes('/Project/PropertyGroup/*')) {
    $properties[$property.Name] = $property.InnerText
  }
  $versions = @{}
  foreach ($dependency in $central.Project.ItemGroup.PackageVersion) {
    # Axiotypic supports its packages only at one shared version.
    if ($dependency.Include -like 'Axiotypic.*' -and $dependency.Version -cne '$(AxiotypicVersion)') {
      throw "Reference $($dependency.Include) at `$(AxiotypicVersion), like every Axiotypic package."
    }
    $resolved = $dependency.Version -replace '\$\(([A-Za-z_][A-Za-z0-9_]*)\)', {
      $name = $_.Groups[1].Value
      if (!$properties.ContainsKey($name)) { throw "Cannot resolve `$($name) in Directory.Packages.props." }
      $properties[$name]
    }
    $versions.Add($dependency.Include, $resolved)
  }

  $core = 'Indelvi.Observations'
  $values = @('Axiotypic.Values', 'Axiotypic.Values.Primitives', 'CommunityToolkit.Diagnostics',
              'CommunityToolkit.HighPerformance', 'System.IO.Hashing')
  $exchange = @('Axiotypic.Measurements', 'Axiotypic.Observations')
  $text = @('Axiotypic.Collections', 'Axiotypic.Globalization')
  $dependencies = @{
    "$core.Abstractions" = $values
    $core = $values + "$core.Abstractions"
    "$core.Exchange" = $values + $exchange + $core
    "$core.EntityFrameworkCore" = $values + "$core.Abstractions" + 'Microsoft.EntityFrameworkCore'
    "$core.Numerics" = $values + $exchange + "$core.Exchange" + 'Axiotypic.Measurements.Numerics' +
                        'Axiotypic.Numerics' + 'Axiotypic.Collections' + 'System.Numerics.Tensors'
    'Indelvi.Speech' = $values + $text + "$core.Abstractions"
    'Indelvi.Speech.EntityFrameworkCore' = $values + $text + 'Indelvi.Speech' + 'Microsoft.EntityFrameworkCore'
    'Indelvi.Language' = $values + $text + "$core.Abstractions" + 'Axiotypic.Language.Annotations'
    'Indelvi.Language.Observations' = $values + $text + $core + 'Indelvi.Speech' + 'Indelvi.Language' +
                                      'Axiotypic.Language.Annotations'
  }
  $projects = @{}
  foreach ($file in Get-Item '*/src/*/*.*proj') {
    $project = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
    # A library that is not ready to ship sets IsPackable to false.
    $packable = dotnet msbuild $project -getProperty:IsPackable
    if ($LASTEXITCODE) { throw "Cannot evaluate $project." }
    if ($packable -eq 'true') { $projects.Add($file.BaseName, $project) }
  }
  $families = @($projects.Values | ForEach-Object { $_.Split('/')[0] } | Sort-Object -Unique)
  $ids = @($projects.Keys)
  if ((Compare-Object $ids $packages.Include) -or (Compare-Object $ids @($dependencies.Keys))) {
    throw 'Every library must have a version and dependency contract.'
  }

  if ($PSBoundParameters.ContainsKey('ReleaseVersion')) {
    if ($CheckOnly) { throw 'CheckOnly cannot stage a release.' }
    Assert-RepositoryVersion $ReleaseVersion
    # Only exempt an explicitly selected release tag pointing to this build.
    if ($tags -ccontains $tag) {
      Assert-ReleaseTag $ReleaseVersion $commit
      $tags = @($tags -cne $tag)
    }
  }
  # Every package is a candidate until the repository version has a release tag. CI checks a released
  # version without staging it.
  $stage = !($CheckOnly -and $tags -ccontains $tag)
  foreach ($package in $packages) {
    $id = $package.Include
    $versions.Add($id, $version)
    if ($stage) {
      $baseline = $package.GetAttribute('BaselineVersion')
      Assert-CandidateVersion -Id $id -Version $version -Baseline $baseline -Tags $tags -Published $Published
    }
  }
  Assert-PackageBaseline -Packages $packages -Version $version -Tags $tags

  # Isolate each run so an earlier build cannot supply a missing package.
  $work = Join-Path $root "artifacts/observations/$([IO.Path]::GetRandomFileName())"
  $null = New-Item -ItemType Directory -Path $work
  $current = Join-Path $work 'current'
  $configFile = Join-Path $work 'NuGet.config'
  Write-Output "Validation directory $work"
  $config = [xml](Get-Content NuGet.config -Raw)
  if ($Offline) {
    $cache = dotnet nuget locals global-packages --list --force-english-output
    if ($LASTEXITCODE -or $cache -notmatch '^global-packages: (.+)$') { throw 'Cannot locate the NuGet cache.' }
    $config = [xml]'<configuration>
      <packageSources><clear /></packageSources>
      <packageSourceMapping><clear /></packageSourceMapping>
    </configuration>'
    Add-PackageSource -Config $config -Name 'cache' -Path $Matches[1] -Pattern '*'
  }
  $config.Save($configFile)

  $baselines = @{}
  $sources = @{}
  foreach ($package in $packages) {
    $id = $package.Include
    $revision = Get-BaselineCommit $package
    # Assert-PackageBaseline has reported each package without a baseline.
    if (!$revision) { continue }
    $baseline = $package.GetAttribute('BaselineVersion')
    if (!$sources.ContainsKey($revision)) {
      $source = Join-Path $work "source-$($sources.Count)"
      git archive --format=zip "--output=$source.zip" $revision
      if ($LASTEXITCODE) { throw "Could not extract baseline $revision for $id." }
      Expand-Archive -LiteralPath "$source.zip" -DestinationPath $source
      $sources[$revision] = $source
    }
    $project = "$($sources[$revision])/$($projects[$id])"
    Restore-Project -Project $project -ConfigFile $configFile
    $pack = @('pack', $project, '-c', 'Release', '--no-restore', '-o', "$work/baseline", '--verbosity', 'quiet')
    Invoke-DotNet @pack
    $baselines[$id] = (Get-Item -LiteralPath "$work/baseline/$id.$baseline.nupkg").FullName
    Write-Output "Baseline $id $baseline from $revision"
  }

  foreach ($family in $families) { Restore-Project -Project "$family/$family.slnf" -ConfigFile $configFile }
  $builtFiles = @{}
  $releaseFiles = @{}
  $hasUnchangedVersions = $false
  foreach ($package in $packages) {
    $id = $package.Include
    $options = @('-p:EnablePackageValidation=true')
    if ($baselines[$id]) { $options += "-p:PackageValidationBaselinePath=$($baselines[$id])" }
    Invoke-DotNet pack $projects[$id] -c Release --no-restore -o $current --verbosity quiet @options
    $contents = @{
      Directory = $current; Id = $id; Versions = $versions; Dependencies = $dependencies[$id]; Commit = $commit
    }
    Assert-Package @contents
    $builtFiles[$id] = "$current/$id.$version.nupkg"
    $releaseFiles[$id] = $builtFiles[$id]
    if ($version -eq $package.GetAttribute('BaselineVersion')) {
      $releaseFiles[$id] = $baselines[$id]
      $hasUnchangedVersions = $true
    }
    Write-Output "Validated $id $version"
  }

  # Exercise the current build even when the version matches a release. A second isolated
  # feed preserves the original dependencies of packages whose version has not advanced.
  $sets = [ordered]@{ current = $builtFiles }
  if ($hasUnchangedVersions) { $sets['release'] = $releaseFiles }
  foreach ($set in $sets.GetEnumerator()) {
    Write-Output "Testing $($set.Key) packages"
    $run = Join-Path $work "test-$($set.Key)"
    $feed = (New-Item -ItemType Directory -Path "$run/feed").FullName
    foreach ($file in $set.Value.Values) { Copy-Item -LiteralPath $file -Destination $feed }
    $testConfig = $config.Clone()
    Add-PackageSource -Config $testConfig -Name 'built' -Path $feed -Pattern 'Indelvi.*'
    $testConfig.Save("$run/NuGet.config")
    $consumerTest = @{
      Work = $run; ConfigFile = "$run/NuGet.config"
      Versions = $versions; ExpectedFiles = $set.Value
    }
    Invoke-ConsumerTest @consumerTest
  }

  if (!$stage) {
    Write-Output "Version $version has release tag $tag. No packages staged."
    return
  }

  # Stage every validated package after every consumer succeeds.
  $staging = (New-Item -ItemType Directory -Path "$work/staging").FullName
  foreach ($package in $packages) {
    foreach ($suffix in @('nupkg', 'snupkg')) {
      Copy-Item -LiteralPath "$current/$($package.Include).$version.$suffix" -Destination $staging
    }
  }
  $bundle = @{ Directory = $staging; Version = $version; Commit = $commit }
  $digest = Write-ReleaseBundle @bundle
  $null = Read-ReleaseBundle @bundle -Digest $digest
  if ($CheckOnly) { return }
  Rename-Item -LiteralPath $staging -NewName 'candidates'
  if ($ReleaseVersion -and $env:GITHUB_OUTPUT) {
    "directory=$work/candidates" >> $env:GITHUB_OUTPUT
    "digest=$digest" >> $env:GITHUB_OUTPUT
  }
  Write-Output "Validated candidates in $work/candidates"
} finally {
  Pop-Location
}

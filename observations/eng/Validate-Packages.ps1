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

$credential = $env:NuGetPackageSourceCredentials_axiotypic
$indelviCredential = $env:NuGetPackageSourceCredentials_indelvi
$env:NuGetPackageSourceCredentials_axiotypic = $null
$env:NuGetPackageSourceCredentials_indelvi = $null
Push-Location "$PSScriptRoot/../.."
try {
  $credentials = @{ axiotypic = $null; indelvi = $null }
  if (!$Offline) { $credentials.axiotypic = $credential }
  $root = $PWD.Path
  $commit = git rev-parse HEAD
  if ($LASTEXITCODE) { throw 'Run validation in a Git checkout.' }
  $tags = @(git tag --list 'observations/v*')
  if ($LASTEXITCODE) { throw 'Cannot read release tags.' }
  $consumers = Join-Path $root 'observations/test/PackageConsumers'
  $contract = [xml](Get-Content "$consumers/Directory.Packages.props" -Raw)
  $packages = $contract.Project.ItemGroup.PackageVersion
  $central = [xml](Get-Content 'Directory.Packages.props' -Raw)
  $versions = @{}
  foreach ($dependency in $central.Project.ItemGroup.PackageVersion) {
    $versions.Add($dependency.Include, $dependency.Version)
  }

  $core = 'Indelvi.Observations'
  $values = @('Axiotypic.Values', 'Axiotypic.Values.Primitives', 'CommunityToolkit.Diagnostics',
              'CommunityToolkit.HighPerformance', 'System.IO.Hashing')
  $exchange = @('Axiotypic.Measurements', 'Axiotypic.Observations')
  $dependencies = @{
    "$core.Abstractions" = $values
    $core = $values + $exchange + "$core.Abstractions"
    "$core.EntityFrameworkCore" = $values + "$core.Abstractions" + 'Microsoft.EntityFrameworkCore'
    "$core.Numerics" = $values + $exchange + $core + 'Axiotypic.Measurements.Numerics' +
                        'Axiotypic.Numerics' + 'System.Numerics.Tensors'
  }
  $projects = @(Get-ChildItem observations/src/*/*.csproj | Select-Object -ExpandProperty BaseName)
  if ((Compare-Object $projects $packages.Include) -or (Compare-Object $projects @($dependencies.Keys))) {
    throw 'Every library must have a version and dependency contract.'
  }

  if ($PSBoundParameters.ContainsKey('ReleaseVersion')) {
    if ($CheckOnly) { throw 'CheckOnly cannot stage a release.' }
    Assert-ReleaseVersion $ReleaseVersion
    # The active tag may identify this very build. Never exempt a tag on a different commit.
    if ($tags -contains "observations/v$ReleaseVersion") {
      Assert-ReleaseTag $ReleaseVersion $commit
      $tags = @($tags -cne "observations/v$ReleaseVersion")
    }
  }
  $candidates = @()
  foreach ($package in $packages) {
    $id = $package.Include
    $version = $package.Version
    $versions.Add($id, $version)
    $baseline = $package.GetAttribute('BaselineVersion')
    if ($baseline -and $tags -notcontains "observations/v$baseline") {
      throw "Missing baseline observations/v$baseline. Fetch the repository tags before validation."
    }
    if ($package.GetAttribute('ReleaseCandidate') -eq 'true') {
      if ($ReleaseVersion -and $version -cne $ReleaseVersion) { continue }
      if ($CheckOnly -and $tags -contains "observations/v$version") { continue }
      Assert-CandidateVersion -Id $id -Version $version -Baseline $baseline -Tags $tags -Published $Published
      $candidates += $id
    }
  }

  if ($ReleaseVersion -and !$candidates.Count) { throw "No packages selected for $ReleaseVersion." }

  # Never reuse stale output, or mix a rebuilt released version with its original dependency graph.
  $work = Join-Path $root "artifacts/observations/$([IO.Path]::GetRandomFileName())"
  $feed = (New-Item -ItemType Directory -Path "$work/feed").FullName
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
  foreach ($package in $packages) {
    $id = $package.Include
    $baseline = $package.GetAttribute('BaselineVersion')
    if (!$baseline) { continue }
    $source = Join-Path $work "source-$baseline"
    if (!(Test-Path -LiteralPath $source)) {
      git archive --format=zip "--output=$source.zip" "refs/tags/observations/v$baseline"
      if ($LASTEXITCODE) { throw "Could not extract observations/v$baseline." }
      Expand-Archive -LiteralPath "$source.zip" -DestinationPath $source
    }
    $project = "$source/observations/src/$id/$id.csproj"
    Restore-Project -Project $project -ConfigFile $configFile -Credentials $credentials
    $pack = @('pack', $project, '-c', 'Release', '--no-restore', '-o', "$work/baseline", '--verbosity', 'quiet')
    Invoke-DotNet @pack
    $baselines[$id] = (Get-Item -LiteralPath "$work/baseline/$id.$baseline.nupkg").FullName
  }

  Restore-Project -Project 'observations/observations.slnf' -ConfigFile $configFile -Credentials $credentials
  $expectedFiles = @{}
  foreach ($package in $packages) {
    $id = $package.Include
    $options = @('-p:EnablePackageValidation=true')
    if ($baselines[$id]) { $options += "-p:PackageValidationBaselinePath=$($baselines[$id])" }
    Invoke-DotNet pack "observations/src/$id/$id.csproj" -c Release --no-restore -o $current --verbosity quiet @options
    Assert-Package -Directory $current -Id $id -Versions $versions -Dependencies $dependencies[$id] -Commit $commit
    $file = "$current/$id.$($package.Version).nupkg"
    if ($package.Version -eq $package.GetAttribute('BaselineVersion')) { $file = $baselines[$id] }
    $expectedFiles[$id] = $file
    Copy-Item -LiteralPath $file -Destination $feed
    Write-Output "Validated $id $($package.Version)"
  }

  # Only the local feed may supply Indelvi packages. A fresh cache prevents a previously restored
  # package with the same ID and version from masking a bad build.
  Add-PackageSource -Config $config -Name 'built' -Path $feed -Pattern 'Indelvi.*'
  $config.Save($configFile)
  $apps = @('Recording.Tests', 'Analysis.Tests', 'Persistence.Tests')
  $consumerTest = @{
    Work = $work; ConfigFile = $configFile; Credentials = $credentials
    Versions = $versions; ExpectedFiles = $expectedFiles; Apps = $apps
  }
  Invoke-ConsumerTest @consumerTest

  # Stage only the explicitly selected, validated identities after every consumer succeeds.
  $groups = $candidates | Group-Object { $versions[$_] }
  foreach ($group in $groups) {
    $staging = (New-Item -ItemType Directory -Path "$work/staging-$($group.Name)").FullName
    foreach ($id in $group.Group) {
      foreach ($suffix in @('nupkg', 'snupkg')) {
        Copy-Item -LiteralPath "$current/$id.$($versions[$id]).$suffix" -Destination $staging
      }
    }
    $bundle = @{ Directory = $staging; Version = $group.Name; Commit = $commit }
    $digest = Write-ReleaseBundle @bundle
    $null = Read-ReleaseBundle @bundle -Digest $digest
    if ($CheckOnly) { continue }
    $name = if (@($groups).Count -eq 1) { 'candidates' } else { "candidates-$($group.Name)" }
    Rename-Item -LiteralPath $staging -NewName $name
    if ($ReleaseVersion -and $env:GITHUB_OUTPUT) {
      "directory=$work/$name" >> $env:GITHUB_OUTPUT
      "digest=$digest" >> $env:GITHUB_OUTPUT
    }
    Write-Output "Validated candidates in $work/$name"
  }
} finally {
  Pop-Location
  $env:NuGetPackageSourceCredentials_axiotypic = $credential
  $env:NuGetPackageSourceCredentials_indelvi = $indelviCredential
}

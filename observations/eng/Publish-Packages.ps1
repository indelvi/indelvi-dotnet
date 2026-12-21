#Requires -Version 7.2
# Invoked by the manual release workflow. Check and Verify use read-only job tokens.
[CmdletBinding()]
param(
  [Parameter(Mandatory)] [string] $Directory,
  [Parameter(Mandatory)] [string] $Version,
  [Parameter(Mandatory)] [string] $Digest,
  [ValidateSet('Check', 'Publish', 'Verify')] [string] $Mode = 'Check'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/PackageChecks.ps1"
. "$PSScriptRoot/PackageConsumers.ps1"
. "$PSScriptRoot/PackageRelease.ps1"
. "$PSScriptRoot/PackageRegistry.ps1"

if ($env:GITHUB_EVENT_NAME -cne 'workflow_dispatch' -or $env:GITHUB_REF -cne 'refs/heads/main' -or
    $env:GITHUB_REPOSITORY -cne 'indelvi/indelvi-dotnet' -or !$env:GITHUB_TOKEN) {
  throw 'Run the release workflow manually from main in the source repository.'
}

$commit = git rev-parse HEAD
if ($LASTEXITCODE -or $commit -cne $env:GITHUB_SHA) { throw 'Unexpected release checkout.' }
if ($Mode -ne 'Check') { Assert-ReleaseTag $Version $commit }
$packages = @(Read-ReleaseBundle -Directory $Directory -Version $Version -Commit $commit -Digest $Digest)
$apps = @(Get-ReleaseConsumer $packages.Id)
if (!$apps.Count) { throw 'Select at least one package with a standalone consumer.' }
$base = "https://nuget.pkg.github.com/$env:GITHUB_REPOSITORY_OWNER"
$auth = [Text.Encoding]::UTF8.GetBytes("$($env:GITHUB_ACTOR):$env:GITHUB_TOKEN")
$registry = @{ Base = $base; Headers = @{ Authorization = "Basic $([Convert]::ToBase64String($auth))" } }

if ($Mode -eq 'Check' -or $Mode -eq 'Publish') {
  $pending = @(Get-UploadPlan -Packages $packages -Version $Version -Registry $registry)
  foreach ($package in $pending) {
    Write-Output "Pending publication of $($package.Id) $Version"
    if ($Mode -eq 'Publish') {
      # Never skip a conflict that arose after preflight. Keep the symbols in the workflow artifact.
      Invoke-DotNet nuget push $package.Path --source "$base/index.json" --api-key $env:GITHUB_TOKEN --no-symbols
      Wait-RegistryVersion -Id $package.Id -Version $Version -Registry $registry
    }
  }
  return
}

# No validation feed, project references or shared NuGet cache in this job.
$credential = "Username=$env:GITHUB_ACTOR;Password=$env:GITHUB_TOKEN"
$env:GITHUB_TOKEN = $null
$work = (New-Item -ItemType Directory -Path "artifacts/observations/$([IO.Path]::GetRandomFileName())").FullName
$config = [xml](Get-Content NuGet.config -Raw)
Add-PackageSource -Config $config -Name 'indelvi' -Path "$base/index.json" -Pattern 'Indelvi.*'
$config.Save("$work/NuGet.config")
$contract = [xml](Get-Content "$PSScriptRoot/../test/PackageConsumers/Directory.Packages.props" -Raw)
$versions = @{}
foreach ($pin in $contract.Project.ItemGroup.PackageVersion) { $versions.Add($pin.Include, $pin.Version) }
$expected = @{}
foreach ($package in $packages) {
  Wait-RegistryVersion -Id $package.Id -Version $Version -Registry $registry
  $expected.Add($package.Id, $package.Path)
}
$consumerTest = @{
  Work = $work; ConfigFile = "$work/NuGet.config"; Versions = $versions
  Credentials = @{ axiotypic = $credential; indelvi = $credential }
  ExpectedFiles = $expected; Apps = $apps
}
Invoke-ConsumerTest @consumerTest

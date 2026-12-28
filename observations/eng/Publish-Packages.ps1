#Requires -Version 7.2
# Invoked by the release workflow. Check compares the staged packages with the feed, Publish pushes them and
# Verify restores them as a consumer would. The feed is public: only Publish needs its API key, which the
# workflow supplies in FEEDZ_PUBLISH_TOKEN.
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
. "$PSScriptRoot/PackageFeed.ps1"

# Keep the token out of every process but the push.
$apiKey = $env:FEEDZ_PUBLISH_TOKEN
$env:FEEDZ_PUBLISH_TOKEN = $null
if (($Mode -eq 'Publish') -ne [bool]$apiKey) { throw 'Publish requires FEEDZ_PUBLISH_TOKEN. Other modes refuse it.' }

# A tag push releases. A manual run from main, or from the branch of the version's line, only rehearses.
$release = $env:GITHUB_EVENT_NAME -ceq 'push' -and $env:GITHUB_REF -ceq "refs/tags/$(Get-ReleaseTag $Version)"
$branches = 'refs/heads/main', "refs/heads/release/$(Get-VersionLine $Version)"
$rehearsal = $env:GITHUB_EVENT_NAME -ceq 'workflow_dispatch' -and $branches -ccontains $env:GITHUB_REF
if ($env:GITHUB_REPOSITORY -cne 'indelvi/indelvi-dotnet' -or !($release -or ($rehearsal -and $Mode -eq 'Check'))) {
  throw 'Push the release tag v<version> to publish, or run the workflow from main or a release branch to rehearse.'
}

$commit = git rev-parse HEAD
if ($LASTEXITCODE -or $commit -cne $env:GITHUB_SHA) { throw 'Unexpected release checkout.' }
if ($release) { Assert-ReleaseTag $Version $commit }
$packages = @(Read-ReleaseBundle -Directory $Directory -Version $Version -Commit $commit -Digest $Digest)
$feed = Get-PackageFeed

# NuGet reads the keys from the environment, which keeps them off the command line. The symbol endpoint
# comes from the feed's service index.
function Invoke-Push {
  param([string] $Path, [string[]] $Options)
  try {
    $env:NUGET_API_KEY = $env:NUGET_SYMBOL_API_KEY = $apiKey
    Invoke-DotNet nuget push $Path --source $feed.Source @Options
  } finally {
    $env:NUGET_API_KEY = $env:NUGET_SYMBOL_API_KEY = $null
  }
}

if ($Mode -eq 'Check' -or $Mode -eq 'Publish') {
  $pending = @(Get-UploadPlan -Feed $feed -Packages $packages -Version $Version)
  Write-Output (Format-UploadPlan -Pending $pending -Total $packages.Count)
  if ($Mode -eq 'Publish') {
    foreach ($package in $pending) {
      # Without --skip-duplicate a concurrent push fails, and the next attempt compares its contents.
      Invoke-Push $package.Path '--no-symbols'
      Wait-FeedPackage -Feed $feed -Package $package -Version $Version
    }
    # Symbols go last, for every package, so that a rerun completes the symbols of an earlier attempt.
    foreach ($package in $packages) {
      Invoke-Push ([IO.Path]::ChangeExtension($package.Path, 'snupkg')) '--skip-duplicate'
    }
    Write-Output "Published $($packages.Count) packages at $Version to $($feed.Source)"
  }
  return
}

# Restore every package anonymously, as a consumer would. No validation feed, project references or shared NuGet
# cache in this job.
$work = (New-Item -ItemType Directory -Path "artifacts/observations/$([IO.Path]::GetRandomFileName())").FullName
$config = [xml](Get-Content NuGet.config -Raw)
Add-PackageSource -Config $config -Name 'indelvi' -Path $feed.Source -Pattern 'Indelvi.*'
$config.Save("$work/NuGet.config")
$versions = @{}
$expected = @{}
foreach ($package in $packages) {
  Wait-FeedPackage -Feed $feed -Package $package -Version $Version
  $versions.Add($package.Id, $Version)
  $expected.Add($package.Id, $package.Path)
}
$consumerTest = @{
  Work = $work; ConfigFile = "$work/NuGet.config"; Versions = $versions; ExpectedFiles = $expected
}
Invoke-ConsumerTest @consumerTest

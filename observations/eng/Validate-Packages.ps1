#Requires -Version 7.2
# Build and exercise release packages locally. This script never contacts a publishing endpoint.
[CmdletBinding()]
param(
  [switch] $Offline,
  # Optional additional registry identities in PackageId/Version form, including releases without a tag.
  [string[]] $Published = @()
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/PackageChecks.ps1"

function Invoke-DotNet {
  & dotnet @args
  if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed with exit code $LASTEXITCODE." }
}

function Add-LocalSource {
  param([xml] $Config, [string] $Name, [string] $Path, [string] $Pattern)
  $source = $Config.CreateElement('add')
  $source.SetAttribute('key', $Name)
  $source.SetAttribute('value', $Path)
  $null = $Config.configuration.packageSources.AppendChild($source)
  $mapping = $Config.CreateElement('packageSource')
  $mapping.SetAttribute('key', $Name)
  $package = $Config.CreateElement('package')
  $package.SetAttribute('pattern', $Pattern)
  $null = $mapping.AppendChild($package)
  $null = $Config.configuration.packageSourceMapping.AppendChild($mapping)
}

# Keep package read credentials out of builds and the programs under test.
function Restore-Project {
  param([string] $Project, [string[]] $Options = @())
  try {
    if (!$Offline) { $env:NuGetPackageSourceCredentials_axiotypic = $credential }
    Invoke-DotNet restore $Project --configfile $configFile --verbosity quiet @Options
  } finally {
    $env:NuGetPackageSourceCredentials_axiotypic = $null
  }
}

$credential = $env:NuGetPackageSourceCredentials_axiotypic
$env:NuGetPackageSourceCredentials_axiotypic = $null
Push-Location "$PSScriptRoot/../.."
try {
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
      Assert-CandidateVersion -Id $id -Version $version -Baseline $baseline -Tags $tags -Published $Published
      $candidates += $id
    }
  }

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
    Add-LocalSource -Config $config -Name 'cache' -Path $Matches[1] -Pattern '*'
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
    Restore-Project $project
    $pack = @('pack', $project, '-c', 'Release', '--no-restore', '-o', "$work/baseline", '--verbosity', 'quiet')
    Invoke-DotNet @pack
    $baselines[$id] = (Get-Item -LiteralPath "$work/baseline/$id.$baseline.nupkg").FullName
  }

  Restore-Project 'observations/observations.slnf'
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
  Add-LocalSource -Config $config -Name 'built' -Path $feed -Pattern 'Indelvi.*'
  $config.Save($configFile)
  $build = Join-Path $work 'consumers'
  $apps = @('Recording.Tests', 'Analysis.Tests', 'Persistence.Tests')
  foreach ($app in $apps) {
    $project = (Get-Item "$consumers/$app/$app.*proj").FullName
    Restore-Project $project @('--packages', "$work/cache", '--artifacts-path', $build)
    $assets = Get-Content "$build/obj/$app/project.assets.json" -Raw | ConvertFrom-Json -AsHashtable
    Assert-ConsumerGraph -Libraries $assets.libraries -Consumer $app -Versions $versions
    $output = Join-Path $work $app
    $publish = @('publish', $project, '-c', 'Release', '--no-restore', '--artifacts-path', $build,
                 '-o', $output, '--verbosity', 'quiet')
    Invoke-DotNet @publish
    if ($app -eq 'Recording.Tests') {
      $executable = if ($IsWindows) { "$output/$app.exe" } else { "$output/$app" }
      & $executable
      if ($LASTEXITCODE) { throw 'Trimmed recording consumer failed.' }
    } else {
      Invoke-DotNet "$output/$app.dll"
    }
    Write-Output "Passed $app"
  }

  # Verify the actual restored bytes, including any released dependency built from a tag.
  foreach ($id in $expectedFiles.Keys) {
    $name = $id.ToLowerInvariant()
    $version = $versions[$id].ToLowerInvariant()
    $restored = "$work/cache/$name/$version/$name.$version.nupkg"
    if ((Get-FileHash -LiteralPath $restored).Hash -ne (Get-FileHash -LiteralPath $expectedFiles[$id]).Hash) {
      throw "The restored package differs from the selected build of $id $version."
    }
  }

  # Stage only the explicitly selected, validated identities after every consumer succeeds.
  $staging = (New-Item -ItemType Directory -Path "$work/staging").FullName
  foreach ($id in $candidates) {
    foreach ($suffix in @('nupkg', 'snupkg')) {
      Copy-Item -LiteralPath "$current/$id.$($versions[$id]).$suffix" -Destination $staging
    }
  }
  Rename-Item -LiteralPath $staging -NewName 'candidates'
  Write-Output "Validated candidates in $work/candidates"
} finally {
  Pop-Location
  $env:NuGetPackageSourceCredentials_axiotypic = $credential
}

# Shared by package validation and clean post-publication verification.
Set-StrictMode -Version Latest

function Invoke-DotNet {
  & dotnet @args
  if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed with exit code $LASTEXITCODE." }
}

function Add-PackageSource {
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

function Restore-Project {
  param([string] $Project, [string] $ConfigFile, [string[]] $Options = @())
  Invoke-DotNet restore $Project --configfile $ConfigFile --verbosity quiet @Options
}

# Every release includes every package, so each run exercises all the consumers.
function Invoke-ConsumerTest {
  param(
    [string] $Work, [string] $ConfigFile,
    [hashtable] $Versions, [hashtable] $ExpectedFiles,
    [string[]] $Apps = @('Recording.Tests', 'Exchange.Tests', 'Analysis.Tests', 'Persistence.Tests', 'Speech.Tests',
                         'Language.Tests')
  )
  $build = Join-Path $work 'consumers'
  $consumers = Join-Path $PSScriptRoot '../test/PackageConsumers'
  $verified = @{}
  foreach ($app in $apps) {
    $project = (Get-Item "$consumers/$app/$app.*proj").FullName
    Restore-Project -Project $project -ConfigFile $ConfigFile -Options @(
      '--no-http-cache', '--packages', "$work/cache", '--artifacts-path', $build)
    $assets = Get-Content "$build/obj/$app/project.assets.json" -Raw | ConvertFrom-Json -AsHashtable
    Assert-ConsumerGraph -Libraries $assets.libraries -Consumer $app -Versions $versions
    # Check each selected package before running code from the restored archive.
    foreach ($id in $ExpectedFiles.Keys) {
      $version = $Versions[$id].ToLowerInvariant()
      if (!$assets.libraries.Contains("$id/$version")) { continue }
      $name = $id.ToLowerInvariant()
      # A feed can add a repository signature, so compare what the packages deliver.
      $restored = [IO.File]::OpenRead("$work/cache/$name/$version/$name.$version.nupkg")
      try { $same = Test-SamePackage $restored "the restored $id $version" $ExpectedFiles[$id] } finally {
        $restored.Dispose()
      }
      if (!$same) { throw "The restored package differs from the selected build of $id $version." }
      $verified[$id] = $true
    }
    $output = Join-Path $work $app
    $publish = @('publish', $project, '-c', 'Release', '--no-restore', '--artifacts-path', $build,
                 '-o', $output, '--verbosity', 'quiet')
    Invoke-DotNet @publish
    if ($app -in @('Recording.Tests', 'Exchange.Tests', 'Speech.Tests', 'Language.Tests')) {
      $executable = if ($IsWindows) { "$output/$app.exe" } else { "$output/$app" }
      & $executable
      if ($LASTEXITCODE) { throw "Trimmed consumer $app failed." }
    } else {
      Invoke-DotNet "$output/$app.dll"
    }
    Write-Output "Passed $app"
  }

  if ($verified.Count -ne $ExpectedFiles.Count) {
    throw 'The consumers did not restore every selected package.'
  }
}

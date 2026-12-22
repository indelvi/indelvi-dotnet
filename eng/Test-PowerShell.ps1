#Requires -Version 7.4
# Lint every tracked or new PowerShell file with the pinned PSScriptAnalyzer. Any finding fails the run.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$version = '1.25.0'
$root = (Get-Item "$PSScriptRoot/..").FullName
$tools = Join-Path $root 'artifacts/tools'
$module = Join-Path $tools "PSScriptAnalyzer/$version/PSScriptAnalyzer.psd1"
if (!(Test-Path -LiteralPath $module)) {
  $null = New-Item -ItemType Directory -Path $tools -Force
  Save-PSResource PSScriptAnalyzer -Version "[$version]" -Repository PSGallery -Path $tools -TrustRepository
}

$modulePath = $env:PSModulePath
Push-Location $root
try {
  # The analyzer looks up commands in the modules on the path. Show it only those that ship with
  # PowerShell, so the result does not depend on what else is installed.
  $env:PSModulePath = Join-Path $PSHOME 'Modules'
  Import-Module $module

  $files = @(git ls-files --cached --others --exclude-standard -- '*.ps1' '*.psm1' '*.psd1' |
    Where-Object { Test-Path -LiteralPath $_ })
  if ($LASTEXITCODE) { throw 'Run the lint in a Git checkout.' }
  if (!$files.Count) { throw 'Found no PowerShell files to lint.' }

  $settings = Join-Path $root 'PSScriptAnalyzerSettings.psd1'
  $count = 0
  foreach ($file in $files) {
    # The analyzer's own rules sometimes throw a NullReferenceException, whatever the file contains. Analyze
    # the file again when they do, up to twice. Any other error stops the run.
    $findings = $null
    for ($attempt = 1; $null -eq $findings; $attempt++) {
      try {
        $findings = @(Invoke-ScriptAnalyzer -Path $file -Settings $settings)
      } catch [NullReferenceException] {
        if ($attempt -eq 3) { throw }
        Write-Warning "PSScriptAnalyzer crashed on $file. Analyzing it again."
      }
    }
    foreach ($finding in $findings) {
      $count++
      $place = "${file}:$($finding.Line):$($finding.Column)"
      Write-Output "$place $($finding.Severity) $($finding.RuleName) $($finding.Message)"
      if ($env:GITHUB_ACTIONS) {
        $properties = "file=$file,line=$($finding.Line),col=$($finding.Column),title=$($finding.RuleName)"
        Write-Output "::error ${properties}::$($finding.Message)"
      }
    }
  }
  Write-Output "PSScriptAnalyzer checked $($files.Count) files and found $count problems."
  if ($count) { exit 1 }
} finally {
  Pop-Location
  $env:PSModulePath = $modulePath
}

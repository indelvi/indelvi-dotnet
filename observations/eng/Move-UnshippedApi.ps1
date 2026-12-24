#Requires -Version 7.2
# Record every published library's unshipped API changes as shipped. Every package ships in each release, so a release
# pull request runs this once, and every library's changes ship together.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/PackageRelease.ps1"

foreach ($library in @(Get-UnshippedLibrary)) {
  Write-Output "$($library.Name): changes recorded: $(Move-ApiList $library.FullName)."
}

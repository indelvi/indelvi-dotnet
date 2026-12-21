# The GitHub Packages NuGet v3 flat container is rooted at download/ under the owner.
Set-StrictMode -Version Latest

function Get-RegistryResponse {
  param([string] $Resource, [hashtable] $Registry)
  $uri = "$($Registry.Base)/download/$Resource"
  Invoke-WebRequest -Uri $uri -Headers $Registry.Headers -TimeoutSec 30 -SkipHttpErrorCheck
}

function Get-RegistryVersion {
  param([string] $Id, [hashtable] $Registry)
  $response = Get-RegistryResponse "$($Id.ToLowerInvariant())/index.json" $Registry
  if ($response.StatusCode -eq 404) { return }
  if ($response.StatusCode -ne 200) { throw "Cannot check $Id on GitHub Packages (HTTP $($response.StatusCode))." }
  $body = $response.Content | ConvertFrom-Json
  if ($body.versions -isnot [array] -or !$body.versions.Count) { throw "Invalid version list for $Id." }
  return $body.versions
}

function Assert-RegistryFile {
  param($Package, [string] $Version, [hashtable] $Registry)
  $name = $Package.Id.ToLowerInvariant()
  $normalized = $Version.ToLowerInvariant()
  $response = Get-RegistryResponse "$name/$normalized/$name.$normalized.nupkg" $Registry
  if ($response.StatusCode -ne 200) { throw "Cannot verify $name $version (HTTP $($response.StatusCode))." }
  $response.RawContentStream.Position = 0
  if ((Get-FileHash -InputStream $response.RawContentStream).Hash -ne (Get-FileHash -LiteralPath $Package.Path).Hash) {
    throw "$name $version already exists with different contents. Choose a new version."
  }
}

function Get-UploadPlan {
  param([array] $Packages, [string] $Version, [hashtable] $Registry)
  # Materialize the entire plan before the first write, even on a retry after a partial release.
  $pending = @()
  foreach ($package in $Packages) {
    foreach ($entry in $package.Required.GetEnumerator()) {
      if ($entry.Value -notin @(Get-RegistryVersion $entry.Key $Registry)) {
        throw "Missing prerequisite $($entry.Key) $($entry.Value) on GitHub Packages."
      }
    }
    if ($Version -in @(Get-RegistryVersion $package.Id $Registry)) {
      Assert-RegistryFile -Package $package -Version $Version -Registry $Registry
      Write-Information "Already published with identical bytes for $($package.Id) $Version" -InformationAction Continue
    } else {
      $pending += $package
    }
  }
  return $pending
}

function Wait-RegistryVersion {
  param([string] $Id, [string] $Version, [hashtable] $Registry)
  for ($attempt = 1; $attempt -le 12; $attempt++) {
    if ($Version -in @(Get-RegistryVersion $Id $Registry)) { return }
    if ($attempt -lt 12) { Start-Sleep -Seconds 10 }
  }
  throw "$Id $Version did not become visible on GitHub Packages."
}

function Get-ReleaseConsumer {
  param([string[]] $Ids)
  if ('Indelvi.Observations' -in $Ids) { 'Recording.Tests' }
  if ('Indelvi.Observations.Exchange' -in $Ids) { 'Exchange.Tests' }
  if ('Indelvi.Observations.Numerics' -in $Ids) { 'Analysis.Tests' }
  # The persistence consumer also checks an abstractions release against the published adapter.
  if ('Indelvi.Observations.EntityFrameworkCore' -in $Ids -or
      'Indelvi.Observations.Abstractions' -in $Ids) { 'Persistence.Tests' }
}

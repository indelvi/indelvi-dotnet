# Releases go to Indelvi's public feed on feedz.io. Reading it needs no credentials.
Set-StrictMode -Version Latest

function Get-PackageFeed {
  $base = 'https://f.feedz.io/indelvi/indelvi-dotnet/nuget'
  @{ Source = "$base/index.json"; Packages = "$base/v3/packages" }
}

# The NuGet flat container, which the service index names PackageBaseAddress.
function Get-FeedResponse {
  param([hashtable] $Feed, [string] $Resource)
  Invoke-WebRequest -Uri "$($Feed.Packages)/$Resource" -TimeoutSec 30 -SkipHttpErrorCheck
}

function Test-FeedVersion {
  param([hashtable] $Feed, [string] $Id, [string] $Version)
  $response = Get-FeedResponse $Feed "$($Id.ToLowerInvariant())/index.json"
  if ($response.StatusCode -eq 404) { return $false }
  if ($response.StatusCode -ne 200) { throw "Cannot check $Id on the feed (HTTP $($response.StatusCode))." }
  $versions = ($response.Content | ConvertFrom-Json).versions
  if ($versions -isnot [array] -or !$versions.Count) { throw "Invalid version list for $Id." }
  return $Version.ToLowerInvariant() -cin $versions
}

function Assert-FeedPackage {
  param([hashtable] $Feed, $Package, [string] $Version)
  $name = $Package.Id.ToLowerInvariant()
  $normalized = $Version.ToLowerInvariant()
  $response = Get-FeedResponse $Feed "$name/$normalized/$name.$normalized.nupkg"
  if ($response.StatusCode -ne 200) { throw "Cannot download $name $Version (HTTP $($response.StatusCode))." }
  $response.RawContentStream.Position = 0
  if (!(Test-SamePackage $response.RawContentStream "$name $Version from the feed" $Package.Path)) {
    throw [IO.InvalidDataException]::new("$($Package.Id) $Version is on the feed with different contents.")
  }
}

function Get-UploadPlan {
  param([hashtable] $Feed, [array] $Packages, [string] $Version)
  # Check every package before the first push, so that a conflict stops the release before it starts. A rerun
  # after a partial release skips what an earlier attempt pushed.
  $pending = @()
  foreach ($package in $Packages) {
    if (Test-FeedVersion -Feed $Feed -Id $package.Id -Version $Version) {
      Assert-FeedPackage -Feed $Feed -Package $package -Version $Version
      $message = "Already on the feed with the same contents: $($package.Id) $Version"
      Write-Information $message -InformationAction Continue
    } else {
      $pending += $package
    }
  }
  return $pending
}

function Format-UploadPlan {
  param([array] $Pending, [int] $Total)
  # Nothing is pending when an earlier attempt pushed every package but not every symbol. Strict mode then rejects
  # $Pending.Id.
  $order = $Pending.Count ? ", in this order: $($Pending.Id -join ', ')" : ''
  return "Packages to publish: $($Pending.Count) of $Total$order"
}

function Wait-FeedPackage {
  param([hashtable] $Feed, $Package, [string] $Version, [int] $DelaySeconds = 10)
  # The version list and the package can become visible at different times after a push.
  for ($attempt = 1; $attempt -le 30; $attempt++) {
    try {
      if (!(Test-FeedVersion -Feed $Feed -Id $Package.Id -Version $Version)) {
        throw "$($Package.Id) $Version did not appear on the feed."
      }
      Assert-FeedPackage -Feed $Feed -Package $Package -Version $Version
      return
    } catch [IO.InvalidDataException] {
      # Different contents at this version are a conflict, even on the first read.
      throw
    } catch {
      if ($attempt -eq 30) { throw }
      Start-Sleep -Seconds $DelaySeconds
    }
  }
}

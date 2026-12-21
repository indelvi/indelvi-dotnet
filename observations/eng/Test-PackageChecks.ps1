#Requires -Version 7.2
# Exercise failure paths without changing a package, Git tag or registry.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/PackageChecks.ps1"
. "$PSScriptRoot/PackageRelease.ps1"
. "$PSScriptRoot/PackageRegistry.ps1"

function Assert-Rejection {
  param([scriptblock] $Check, [string] $Message)
  try {
    & $Check
  } catch {
    if ($_.Exception.Message -notlike $Message) { throw }
    return
  }
  throw "Expected validation to reject the fixture with '$Message'."
}

$id = 'Indelvi.Observations'
$next = '1.1.0-preview.1'
$prior = '1.0.0'
Assert-CandidateVersion -Id $id -Version $next -Baseline $prior -Tags @("observations/v$prior")
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version $prior -Baseline $prior
} '*must advance*'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version $next -Tags @("observations/v$next")
} '*already has a release tag*'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version "$next+rebuild" -Published @("$id/$next")
} '*already in the supplied package inventory*'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version $next -Published @("$id/$next+published")
} '*already in the supplied package inventory*'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version $next -Published @("$id@$next")
} '*Expected PackageId/Version*'

foreach ($alias in @('1.1', '1.1.0.0', '01.001.0+published')) {
  Assert-Rejection {
    Assert-CandidateVersion -Id $id -Version '1.1.0' -Published @("$id/$alias")
  } '*already in the supplied package inventory*'
  Assert-Rejection {
    Assert-CandidateVersion -Id $id -Version $alias -Published @("$id/1.1.0")
  } '*already in the supplied package inventory*'
  Assert-Rejection {
    Assert-CandidateVersion -Id $id -Version '1.1.0' -Tags @("observations/v$alias")
  } '*already has a release tag*'
}
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version $next -Tags @("observations/v$next+published")
} '*already has a release tag*'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version "$next+rebuild" -Tags @('observations/v1.1.0.0-PREVIEW.1+published')
} '*already has a release tag*'
Assert-CandidateVersion -Id $id -Version '1.1.0' -Tags @("observations/v$next", 'other/v1.1') -Published @(
  "$id/1.1.0.1", "$id.Numerics/1.1", "$id/1.1.0-preview.1")
Assert-CandidateVersion -Id $id -Version $next -Tags @('observations/v1.1.0-preview.2+published')
Assert-CandidateVersion -Id $id -Version '1.1.0.1' -Baseline '1.1'
Assert-CandidateVersion -Id $id -Version '1.1.0-preview.10' -Baseline '1.1.0-preview.2'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version '1.1' -Baseline '1.1.0.0+published'
} '*must advance*'

$versions = @{ $id = $next; "$id.Abstractions" = $prior }
$libraries = @{ "$id/$next" = @{ type = 'package' }; "$id.Abstractions/$prior" = @{ type = 'package' } }
$recording = { Assert-ConsumerGraph -Libraries $libraries -Consumer 'Recording.Tests' -Versions $versions }
& $recording
foreach ($extra in @('FSharp.Core', 'Axiotypic.Numerics', 'Microsoft.EntityFrameworkCore', 'Axiotypic.Measurements')) {
  $libraries["$extra/$prior"] = @{ type = 'package' }
  Assert-Rejection $recording '*Unexpected dependency graph*'
  $libraries.Remove("$extra/$prior")
}
$libraries["$id/$next"].type = 'project'
Assert-Rejection $recording '*non-package reference*'

$props = [xml](Get-Content "$PSScriptRoot/../../Directory.Build.props" -Raw)
$url = $props.SelectSingleNode('/Project/PropertyGroup/RepositoryUrl').InnerText
$fixture = [xml]@"
<metadata>
  <id>$id</id>
  <version>$next</version>
  <authors>Indelvi</authors>
  <license type="expression">MIT</license>
  <readme>README.md</readme>
  <description>Fixture</description>
  <repository type="git" commit="fixture" url="$url" />
  <projectUrl>$url</projectUrl>
  <dependencies>
    <group targetFramework="net11.0">
      <dependency id="$id.Abstractions" version="$prior" />
    </group>
  </dependencies>
</metadata>
"@
$manifest = {
  $expected = @{ Id = $id; Versions = $versions; Dependencies = "$id.Abstractions"; Commit = 'fixture' }
  Assert-PackageManifest -Metadata $fixture.metadata @expected
}
& $manifest
$fixture.metadata.dependencies.group.dependency.version = $next
Assert-Rejection $manifest '*requires*Expected*'
$fixture.metadata.dependencies.group.dependency.id = 'FSharp.Core'
Assert-Rejection $manifest '*Unexpected dependencies*'
$fixture.metadata.license.InnerText = 'unknown'
Assert-Rejection $manifest '*Incomplete package metadata*'

Assert-ReleaseVersion $next
foreach ($invalid in @('', 'observations/v1.0.0', '1.0', '1.0.0+build', '1.0.0-', "1.0.0`nother")) {
  Assert-Rejection { Assert-ReleaseVersion $invalid } '*canonical package version*'
}
Assert-Rejection { Assert-ReleaseTag '0.1.0' 'not-a-commit' } '*must point to*'
$baselineCommit = git rev-parse --verify 'refs/tags/observations/v0.1.0^{commit}'
if ($LASTEXITCODE) { throw 'Fetch the family release tags before testing the release rules.' }
Assert-ReleaseTag '0.1.0' $baselineCommit
$pin = ([xml]'<PackageVersion Include="Fixture" />').DocumentElement
if (Get-BaselineCommit $pin) { throw 'A new package has no baseline.' }
$pin.SetAttribute('BaselineCommit', $baselineCommit)
Assert-Rejection { Get-BaselineCommit $pin } '*requires BaselineVersion*'
$pin.SetAttribute('BaselineVersion', '0.0.0-unused')
if ((Get-BaselineCommit $pin) -cne $baselineCommit) { throw 'Expected the pinned commit of an untagged release.' }
$pin.SetAttribute('BaselineCommit', 'HEAD')
Assert-Rejection { Get-BaselineCommit $pin } '*full source commit*'
$pin.SetAttribute('BaselineCommit', ('0' * 40))
Assert-Rejection { Get-BaselineCommit $pin } '*Missing baseline*'
$pin.RemoveAttribute('BaselineCommit')
Assert-Rejection { Get-BaselineCommit $pin } '*Missing baseline refs/tags/observations/v0.0.0-unused*'
$pin.SetAttribute('BaselineVersion', '0.1.0')
if ((Get-BaselineCommit $pin) -cne $baselineCommit) { throw 'Expected the commit of the family release tag.' }

Assert-Rejection {
  Get-ReleasePackage -Directory $PSScriptRoot -Version '0.0.0-unused' -Commit 'fixture'
} '*No packages selected*'

# Exercise the real inventory and retry logic against in-memory NuGet responses.
function Get-RegistryResponse {
  param([string] $Resource, [hashtable] $Registry)
  if (!$Registry.ContainsKey($Resource)) { return @{ StatusCode = 404 } }
  return $Registry[$Resource]
}

$packages = @(
  [pscustomobject]@{ Id = $id; Path = $PSCommandPath; Required = @{ "$id.Abstractions" = $prior } }
  [pscustomobject]@{ Id = "$id.Numerics"; Path = $PSCommandPath; Required = @{} }
)
$feed = @{}
$plan = { Get-UploadPlan -Packages $packages -Version $next -Registry $feed }
Assert-Rejection $plan '*Missing prerequisite*'
$feed['indelvi.observations.abstractions/index.json'] = @{ StatusCode = 200; Content = '{"versions":["1.0.0"]}' }
if ((@(& $plan).Id -join ',') -cne "$id,$id.Numerics") { throw 'Incorrect upload order.' }
if ((@(Get-ReleaseConsumer $packages.Id) -join ',') -ne 'Recording.Tests,Analysis.Tests') {
  throw 'Expected recording and analysis consumers for the preview.'
}
if ((@(Get-ReleaseConsumer $id, "$id.Exchange") -join ',') -ne 'Recording.Tests,Exchange.Tests') {
  throw 'Expected the exchange consumer for an exchange release.'
}
if ((@(Get-ReleaseConsumer "$id.Abstractions") -join ',') -ne 'Persistence.Tests') {
  throw 'Expected the persistence consumer for an abstractions release.'
}
$index = 'indelvi.observations/index.json'
$feed[$index] = @{ StatusCode = 401 }
Assert-Rejection $plan '*HTTP 401*'
$feed[$index] = @{ StatusCode = 200; Content = '{"versions":[]}' }
Assert-Rejection $plan '*Invalid version list*'
$feed[$index] = @{ StatusCode = 200; Content = '{"versions":["1.1.0-preview.1"]}' }
$file = "indelvi.observations/$next/indelvi.observations.$next.nupkg"
Assert-Rejection $plan '*Cannot verify*HTTP 404*'
$feed[$file] = @{ StatusCode = 200; RawContentStream = [IO.MemoryStream]::new() }
Assert-Rejection $plan '*already exists with different contents*'
$feed[$file].RawContentStream = [IO.MemoryStream]::new([IO.File]::ReadAllBytes($PSCommandPath))
$remaining = @(& $plan)
if ($remaining.Count -ne 1 -or $remaining[0].Id -cne "$id.Numerics") { throw 'Retry must skip only identical bytes.' }
Write-Output 'Release rule checks passed.'

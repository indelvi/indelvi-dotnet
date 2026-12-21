#Requires -Version 7.2
# Exercise failure paths without changing a package, Git tag or registry.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/PackageChecks.ps1"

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
foreach ($extra in @('FSharp.Core', 'Axiotypic.Numerics', 'Microsoft.EntityFrameworkCore')) {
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
  Assert-PackageManifest -Metadata $fixture.metadata -Id $id -Versions $versions -Dependencies "$id.Abstractions" -Commit 'fixture'
}
& $manifest
$fixture.metadata.dependencies.group.dependency.version = $next
Assert-Rejection $manifest '*requires*Expected*'
$fixture.metadata.dependencies.group.dependency.id = 'FSharp.Core'
Assert-Rejection $manifest '*Unexpected dependencies*'
$fixture.metadata.license.InnerText = 'unknown'
Assert-Rejection $manifest '*Incomplete package metadata*'
Write-Output 'Release rule checks passed.'

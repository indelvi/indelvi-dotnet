#Requires -Version 7.2
# Exercise failure paths without changing a package, Git tag or registry.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/PackageChecks.ps1"
. "$PSScriptRoot/PackageRelease.ps1"
. "$PSScriptRoot/PackageFeed.ps1"

function Assert-Rejection {
  param([scriptblock] $Check, [string] $Message)
  try {
    & $Check
  } catch {
    if ($_.Exception.Message -notlike $Message) { throw }
    # A rejection can come from a Git command that fails on purpose. Its exit code must not become the script's.
    $global:LASTEXITCODE = 0
    return
  }
  throw "Expected validation to reject the fixture with '$Message'."
}

$id = 'Indelvi.Observations'
$next = '1.1.0-preview.1'
$prior = '1.0.0'
Assert-CandidateVersion -Id $id -Version $next -Baseline $prior -Tags @("v$prior", "observations/v$prior")
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version $prior -Baseline $prior
} '*must advance*'
foreach ($tag in @("v$next", "observations/v$next")) {
  Assert-Rejection {
    Assert-CandidateVersion -Id $id -Version $next -Tags @($tag)
  } '*already has a release tag*'
}
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version "$next+rebuild" -Published @("$id/$next")
} '*already in the supplied package inventory*'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version $next -Published @("$id/$next+published")
} '*already in the supplied package inventory*'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version $next -Published @("$id@$next")
} '*Expected PackageId/Version*'
Assert-Rejection { Assert-CandidateVersion -Id $id -Version 'latest' } "*Invalid package version 'latest'*"

foreach ($alias in @('1.1', '1.1.0.0', '01.001.0+published')) {
  Assert-Rejection {
    Assert-CandidateVersion -Id $id -Version '1.1.0' -Published @("$id/$alias")
  } '*already in the supplied package inventory*'
  Assert-Rejection {
    Assert-CandidateVersion -Id $id -Version $alias -Published @("$id/1.1.0")
  } '*already in the supplied package inventory*'
  Assert-Rejection {
    Assert-CandidateVersion -Id $id -Version '1.1.0' -Tags @("v$alias")
  } '*already has a release tag*'
}
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version $next -Tags @("v$next+published")
} '*already has a release tag*'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version "$next+rebuild" -Tags @('observations/v1.1.0.0-PREVIEW.1+published')
} '*already has a release tag*'
Assert-CandidateVersion -Id $id -Version '1.1.0' -Tags @("v$next", 'other/v1.1', 'verified') -Published @(
  "$id/1.1.0.1", "$id.Numerics/1.1", "$id/1.1.0-preview.1")
Assert-CandidateVersion -Id $id -Version $next -Tags @('v1.1.0-preview.2+published')
Assert-CandidateVersion -Id $id -Version '1.1.0.1' -Baseline '1.1'
Assert-CandidateVersion -Id $id -Version '1.1.0-preview.10' -Baseline '1.1.0-preview.2'
Assert-Rejection {
  Assert-CandidateVersion -Id $id -Version '1.1' -Baseline '1.1.0.0+published'
} '*must advance*'

$consumers = @(Get-Item "$PSScriptRoot/../test/PackageConsumers/*/*.*proj").BaseName
Assert-ConsumerSet $consumers
foreach ($name in $consumers) {
  Assert-Rejection { Assert-ConsumerSet @($consumers -ne $name) } "*missing $name.*"
}
Assert-Rejection { Assert-ConsumerSet ($consumers + 'Other.Tests') } '*unknown Other.Tests.*'

$versions = @{ $id = $next; "$id.Abstractions" = $prior }
$libraries = @{ "$id/$next" = @{ type = 'package' }; "$id.Abstractions/$prior" = @{ type = 'package' } }
$recording = { Assert-ConsumerGraph -Libraries $libraries -Consumer 'Recording.Tests' -Versions $versions }
& $recording
foreach ($extra in @('FSharp.Core', 'Axiotypic.Numerics', 'Axiotypic.DataFrames', 'Axiotypic.Statistics',
                     'Microsoft.EntityFrameworkCore', 'Axiotypic.Measurements')) {
  $libraries["$extra/$prior"] = @{ type = 'package' }
  Assert-Rejection $recording '*Unexpected dependency graph*'
  $libraries.Remove("$extra/$prior")
}
$speech = @{ "$id.Abstractions/$prior" = @{ type = 'package' }; "Indelvi.Speech/$next" = @{ type = 'package' } }
$versions['Indelvi.Speech'] = $next
$speaking = { Assert-ConsumerGraph -Libraries $speech -Consumer 'Speech.Tests' -Versions $versions }
& $speaking
foreach ($extra in @($id, 'Axiotypic.Numerics', 'Axiotypic.DataFrames', 'Axiotypic.Statistics',
                     'Microsoft.EntityFrameworkCore')) {
  $speech["$extra/$next"] = @{ type = 'package' }
  Assert-Rejection $speaking '*Unexpected dependency graph*'
  $speech.Remove("$extra/$next")
}
$elements = @{ "$id.Abstractions/$prior" = @{ type = 'package' } }
foreach ($name in @($id, 'Indelvi.Speech', 'Indelvi.Elements', 'Indelvi.Elements.Observations')) {
  $versions[$name] = $next
  $elements["$name/$next"] = @{ type = 'package' }
}
$recordingElements = { Assert-ConsumerGraph -Libraries $elements -Consumer 'Elements.Tests' -Versions $versions }
& $recordingElements
foreach ($extra in @("$id.Exchange", 'Axiotypic.Observations', 'Microsoft.EntityFrameworkCore')) {
  $versions[$extra] = $next
  $elements["$extra/$next"] = @{ type = 'package' }
  Assert-Rejection $recordingElements '*Unexpected dependency graph*'
  $elements.Remove("$extra/$next")
}
$elements.Remove("Indelvi.Speech/$next")
Assert-Rejection $recordingElements '*Unexpected dependency graph*'
$versions[$id] = $prior
Assert-Rejection $recording "*resolved unexpected package $id/$next*"
$versions[$id] = $next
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
$speechManifest = "<package>$($fixture.OuterXml.Replace("<id>$id</id>", '<id>Indelvi.Speech</id>'))</package>"
$manifest = {
  $expected = @{ Id = $id; Versions = $versions; Dependencies = "$id.Abstractions"; Commit = 'fixture' }
  Assert-PackageManifest -Metadata $fixture.metadata @expected
}
& $manifest
# Each case changes one fact in the manifest.
$group = '<group targetFramework="net10.0" />'
$incomplete = "*Incomplete package metadata for $id*"
$source = "*Unexpected repository or source revision for $id*"
foreach ($case in @(
    @{ Old = "<id>$id</id>"; New = '<id>Other</id>'; Message = "*Unexpected package identity for $id*" }
    @{ Old = "<version>$next<"; New = "<version>$prior<"; Message = "*Unexpected package identity for $id*" }
    @{ Old = '<authors>Indelvi<'; New = '<authors>Other<'; Message = $incomplete }
    @{ Old = 'type="expression"'; New = 'type="file"'; Message = $incomplete }
    @{ Old = '>MIT<'; New = '>unknown<'; Message = $incomplete }
    @{ Old = '>README.md<'; New = '>OTHER.md<'; Message = $incomplete }
    @{ Old = '>Fixture<'; New = '><'; Message = $incomplete }
    @{ Old = '>Fixture<'; New = '>Package Description<'; Message = $incomplete }
    @{ Old = 'type="git"'; New = 'type="other"'; Message = $source }
    @{ Old = 'commit="fixture"'; New = 'commit="other"'; Message = $source }
    @{ Old = $url; New = 'https://example.org'; Message = $source }
    @{ Old = "<projectUrl>$url<"; New = '<projectUrl>https://example.org<'; Message = $source }
    @{ Old = 'net11.0'; New = 'net10.0'; Message = '*must declare one net11.0 dependency group*' }
    @{ Old = '</group>'; New = "</group>$group"; Message = '*must declare one net11.0 dependency group*' }
  )) {
  $text = $fixture.OuterXml
  $fixture.LoadXml($text.Replace($case.Old, $case.New))
  if ($fixture.OuterXml -ceq $text) { throw "The fixture has no $($case.Old)." }
  Assert-Rejection $manifest $case.Message
  $fixture.LoadXml($text)
}
# A stable package must not depend on a prerelease, even at the version that the release expects.
$versions[$id] = $fixture.metadata.version = '1.1.0'
& $manifest
$versions["$id.Abstractions"] = $fixture.metadata.dependencies.group.dependency.version = $next
Assert-Rejection $manifest "*Stable package $id depends on prerelease package $id.Abstractions*"
$versions[$id] = $fixture.metadata.version = $next
$versions["$id.Abstractions"] = $prior
Assert-Rejection $manifest '*requires*Expected*'
$fixture.metadata.dependencies.group.dependency.id = 'FSharp.Core'
Assert-Rejection $manifest '*Unexpected dependencies*'

# Any canonical version can be a baseline. A new release takes only preview.N or rc.N labels.
foreach ($valid in @($next, '1.0.0', '1.0.0-rc.2', '0.0.0-preview.10')) { Assert-ReleaseVersion $valid }
foreach ($invalid in @('', 'v1.0.0', '1.0', '01.0.0', '1.0.0+build', '1.0.0-', '1.0.0-alpha.1', '1.0.0-rc',
                       '1.0.0-preview.0', '1.0.0-preview.01', '1.0.0-dev.1', "1.0.0`nother")) {
  Assert-Rejection { Assert-ReleaseVersion $invalid } '*Use MAJOR.MINOR.PATCH*'
}
Assert-CanonicalVersion '0.0.0-unused'
foreach ($invalid in @('', 'observations/v1.0.0', '1.0', '01.0.0', '1.0.0+build', '1.0.0-', "1.0.0`nother")) {
  Assert-Rejection { Assert-CanonicalVersion $invalid } '*canonical package version*'
}

# Each release advances past every earlier tag, including the family tags from before one shared version.
Assert-VersionAdvance $next @('v1.0.0', 'observations/v1.1.0-preview.0', 'verified', 'other', 'v1.2')
foreach ($tag in @("v$next", 'observations/v1.1.0', 'v1.1.0-rc.1', 'v2.0.0-preview.1')) {
  Assert-Rejection { Assert-VersionAdvance $next @('v1.0.0', $tag) } "*advance past the earlier release $tag*"
}

# A line's own branch releases only fixes to it, whatever later lines there are.
$lines = @('v0.22.0-rc.1', 'v0.23.0', 'v0.23.1', 'v0.24.0', 'v1.2.0', 'observations/v0.23.9-other')
foreach ($fix in @('0.23.10', '0.24.1-rc.1', '1.2.1')) { Assert-VersionFix $fix $lines }
foreach ($case in @(
    @('0.23.1', '0.23.1 must advance past the earlier release v0.23.1.')
    @('0.23.2', '0.23.2 must advance past the earlier release observations/v0.23.9-other.')
    @('0.22.1', 'Release 0.22.0 from main before a fix to it.')
    @('0.25.0', 'Release 0.25.0 from main before a fix to it.'))) {
  Assert-Rejection { Assert-VersionFix $case[0] $lines } "*$($case[1])*"
}
$lines += 'v1.3.0-preview.1'
foreach ($case in @(
    @('1.3.0', 'v1.2.0', $true), @('1.2.1', 'v1.2.0', $true), @('0.23.2', 'v0.23.1', $false)
    @('1.3.0-preview.2', 'v1.3.0-preview.1', $false), @('0.22.0', '', $false))) {
  $position = Get-ReleasePosition $case[0] $lines
  if ($position.Previous -cne $case[1] -or $position.IsLatest -ne $case[2]) {
    throw "Unexpected place for $($case[0]) after $($position.Previous)."
  }
}

# The whole check, on a fix from the branch of its line and on a commit that is on neither branch.
$fixture = Join-Path ([IO.Path]::GetTempPath()) "release-$([guid]::NewGuid())"
try {
  $null = New-Item -ItemType Directory -Path $fixture
  Push-Location $fixture
  $git = @('-c', 'user.name=Test', '-c', 'user.email=test@example.invalid', '-c', 'commit.gpgSign=false')
  git init --quiet --initial-branch=main
  git @git commit --quiet --allow-empty --message 'main'
  git update-ref refs/remotes/origin/main HEAD
  git @git commit --quiet --allow-empty --message 'fix'
  git update-ref refs/remotes/origin/release/1.0 HEAD
  $found = @('main', 'release/1.0', 'release/1.1' | Where-Object { Test-RemoteBranch $_ })
  if ("$found" -cne 'release/1.0') { throw "Expected the fix only on release/1.0, not on '$found'." }
  git checkout --quiet --detach refs/remotes/origin/main
  if (!(Test-RemoteBranch main)) { throw 'Expected the commit on main.' }
} finally {
  Pop-Location
  Remove-Item -LiteralPath $fixture -Recurse -Force
}
if ((Get-ReleaseTag $next) -cne "v$next") { throw 'Expected one release tag for the repository.' }
Assert-Rejection { Assert-ReleaseTag '0.1.0' 'not-a-commit' } '*must point to*'
$familyCommit = git rev-parse --verify 'refs/tags/observations/v0.1.0^{commit}'
if ($LASTEXITCODE) { throw 'Fetch the release tags before testing the release rules.' }
Assert-TagCommit 'observations/v0.1.0' $familyCommit
Assert-Rejection { Assert-ReleaseTag '0.3.0-preview.2' $familyCommit } '*Tag v0.3.0-preview.2 must point to*'
# A family tag from before the packages shared a version is not a release tag.
Assert-Rejection { Assert-ReleaseTag '0.1.0' $familyCommit } '*Tag v0.1.0 must point to*'
$pin = ([xml]'<PackageVersion Include="Fixture" />').DocumentElement
if (Get-BaselineCommit $pin) { throw 'A new package has no baseline.' }
$pin.SetAttribute('BaselineVersion', '0.3.0-preview.2')
$releaseCommit = git rev-parse --verify 'refs/tags/v0.3.0-preview.2^{commit}'
if ((Get-BaselineCommit $pin) -cne $releaseCommit) { throw 'Expected the commit of the release tag.' }
$pin.SetAttribute('BaselineVersion', '0.0.0-unused')
Assert-Rejection { Get-BaselineCommit $pin } '*Missing baseline refs/tags/v0.0.0-unused*'
$pin.SetAttribute('BaselineVersion', '0.1.0')
Assert-Rejection { Get-BaselineCommit $pin } '*Missing baseline refs/tags/v0.1.0*'

# The last release is the baseline of every package that it includes. These cases read the pins in real release
# tags. Indelvi.Speech was new in 0.3.0-preview.2, and Indelvi.Language in 0.3.0-preview.3.
$family = @('observations/v0.1.0', 'observations/v0.2.0-preview.1', 'video/v0.2.0')
$order = @(Get-RepositoryRelease '1.1.0' @(
    'v1.1.0-preview.2', 'v1.1.0-preview.10', 'v1.1.0', 'v1.2.0', 'v1.0', 'other'))
if (($order -join ' ') -cne '1.1.0 1.1.0-preview.10 1.1.0-preview.2') { throw "Unexpected releases $order." }
if (@(Get-RepositoryRelease '1.1.0' $family) -or @(Get-RepositoryRelease '1.1.0' @())) {
  throw 'Only a shared tag marks a release of every package.'
}
if (Compare-Object @(Get-ReleasedPackageId '0.3.0-preview.1') @(
    $id, "$id.Abstractions", "$id.EntityFrameworkCore", "$id.Exchange", "$id.Numerics")) {
  throw 'Unexpected packages in v0.3.0-preview.1.'
}
Assert-Rejection { Get-ReleasedPackageId '0.0.0-unused' 2>$null } '*Cannot read the package pins in v0.0.0-unused*'

function Get-BaselineReport {
  # Each pin is 'PackageId BaselineVersion', or only the package ID. Warnings join the output.
  param([string] $Version, [string[]] $Tags, [string[]] $Pins)
  $packages = foreach ($entry in $Pins) {
    $name, $baseline = $entry.Split(' ')
    $package = ([xml]"<PackageVersion Include='$name' />").DocumentElement
    if ($baseline) { $package.SetAttribute('BaselineVersion', $baseline) }
    $package
  }
  Assert-PackageBaseline -Packages $packages -Version $Version -Tags $Tags 3>&1
}
$shared = @('v0.3.0-preview.1', 'v0.3.0-preview.2', 'v0.3.0-preview.3')
$old = @("$id 0.3.0-preview.2", 'Indelvi.Speech 0.3.0-preview.2')
$moved = @("$id 0.3.0-preview.3", 'Indelvi.Speech 0.3.0-preview.3')
$movedLanguage = 'Indelvi.Language 0.3.0-preview.3'
$missing = 'Not compared: {0} has no baseline, because {1}.'
$newLanguage = $missing -f 'Indelvi.Language', 'the release 0.3.0-preview.2 does not include it'
$accepted = @(
  # After the follow-up pull request, every released package is compared.
  @{ Version = '0.3.0-preview.3'; Tags = $family + $shared; Pins = $moved + $movedLanguage; Report = @() }
  @{
    Version = '0.3.0-preview.4'; Tags = $shared; Pins = $moved + $movedLanguage + 'Indelvi.New'
    Report = @($missing -f 'Indelvi.New', 'the release 0.3.0-preview.3 does not include it')
  }
  @{
    Version = '0.3.0'; Tags = @(); Pins = @('Indelvi.New')
    Report = @($missing -f 'Indelvi.New', 'no earlier release includes it')
  }
  # An old branch has the baselines of its own last release.
  @{ Version = '0.3.0-preview.2'; Tags = $shared; Pins = $old; Report = @() }
  # The publish workflow leaves out the tag that it is releasing. CI sees that tag, and warns about the same pins.
  @{ Version = '0.3.0-preview.3'; Tags = $shared[0..1]; Pins = $old + 'Indelvi.Language'; Report = @($newLanguage) }
  @{
    Version = '0.3.0-preview.3'; Tags = $shared; Pins = $old + 'Indelvi.Language'
    Report = @('WARNING: No baseline names the last release, 0.3.0-preview.3, yet.*', $newLanguage)
  }
  # A family tag was not a release of every package, so it does not make the first shared release's pins old.
  @{
    Version = '0.3.0-preview.1'; Tags = $family + $shared[0]; Pins = @("$id 0.1.0", "$id.Exchange")
    Report = @('WARNING: No baseline names the last release, 0.3.0-preview.1, yet.*'
               $missing -f "$id.Exchange", 'no earlier release includes it')
  }
)
foreach ($case in $accepted) {
  $expected = $case.Report
  $case.Remove('Report')
  $report = @(Get-BaselineReport @case | ForEach-Object {
      if ($_ -is [System.Management.Automation.WarningRecord]) { "WARNING: $_" } else { $_ }
    })
  $same = $report.Count -eq $expected.Count
  for ($line = 0; $same -and $line -lt $expected.Count; $line++) { $same = $report[$line] -clike $expected[$line] }
  if (!$same) { throw "Expected '$($expected -join ' | ')' but found '$($report -join ' | ')'." }
}

$older = '*baseline of {0}, {1}, is older than the release {2}. Set its BaselineVersion to 0.3.0-preview.3.*'
$newer = '*baseline of {0}, {1}, is newer than the release {2}. Set its BaselineVersion to {2}.*'
$absent = '*{0} has no baseline, but the release {1} includes it. Set its BaselineVersion to 0.3.0-preview.3.'
$rejected = @(
  # The next release needs the follow-up pull request.
  @{
    Version = '0.3.0-preview.4'; Pins = $old + 'Indelvi.Language'
    Message = $older -f $id, '0.3.0-preview.2', '0.3.0-preview.3'
  }
  # The follow-up pull request moves every pin, and gives each new package its first baseline.
  @{
    Version = '0.3.0-preview.3'; Pins = @($moved[0], $old[1])
    Message = $older -f 'Indelvi.Speech', '0.3.0-preview.2', '0.3.0-preview.3'
  }
  @{
    Version = '0.3.0-preview.3'; Pins = $moved + 'Indelvi.Language'
    Message = $absent -f 'Indelvi.Language', '0.3.0-preview.3'
  }
  @{
    Version = '0.3.0-preview.4'; Pins = $moved + 'Indelvi.Language'
    Message = $absent -f 'Indelvi.Language', '0.3.0-preview.3'
  }
  # An old branch must not compare its packages with a later release.
  @{
    Version = '0.3.0-preview.2'; Pins = @($moved[0], $old[1])
    Message = $newer -f $id, '0.3.0-preview.3', '0.3.0-preview.2'
  }
  # Waiting for the follow-up does not excuse a pin that was already wrong before the release.
  @{
    Version = '0.3.0-preview.3'; Pins = @("$id 0.3.0-preview.1", $old[1])
    Message = $older -f $id, '0.3.0-preview.1', '0.3.0-preview.2'
  }
  @{ Version = '0.3.0-preview.3'; Pins = @($id, $old[1]); Message = $absent -f $id, '0.3.0-preview.2' }
  @{ Version = '0.3.0-preview.4'; Pins = @("$id 0.3"); Message = '*canonical package version*' }
)
foreach ($case in $rejected) {
  $message = $case.Message
  $case.Remove('Message')
  Assert-Rejection { $null = Get-BaselineReport -Tags $shared @case } $message
}

# A release that failed before it pushed a package keeps its tag, and is no package's baseline.
$contract = '<Project><PropertyGroup><FailedReleases>{0}</FailedReleases></PropertyGroup></Project>'
if ((@(Get-FailedRelease ($contract -f ' 0.4.0; 0.4.1-rc.1 ')) -join ' ') -cne '0.4.0 0.4.1-rc.1') {
  throw 'Expected both failed releases.'
}
# A tag with a label that no release can have still counts as a release, so the list must accept its version.
$mistyped = @(Get-RepositoryRelease '0.4.0' @('v0.4.0-beta.1'))
if ("$mistyped" -cne '0.4.0-beta.1' -or (Get-FailedRelease ($contract -f "$mistyped")) -cne '0.4.0-beta.1') {
  throw 'Expected the list to accept any version that a tag can add.'
}
foreach ($none in @(($contract -f ''), '<Project />')) {
  if (@(Get-FailedRelease $none)) { throw 'Expected no failed release.' }
}
Assert-Rejection { Get-FailedRelease ($contract -f 'v0.4.0') } '*canonical package version*'
$readFailed = ${function:Get-FailedRelease}
try {
  function Get-FailedRelease { '0.3.0-preview.3' }
  $case = @{ Version = '0.3.0-preview.4'; Tags = $shared; Pins = $old + 'Indelvi.Language' }
  if (@(Get-BaselineReport @case) -cne $newLanguage) { throw 'A failed release must not be a baseline.' }
  $case.Pins = $moved + $movedLanguage
  Assert-Rejection { $null = Get-BaselineReport @case } ($newer -f $id, '0.3.0-preview.3', '0.3.0-preview.2')
} finally {
  ${function:Get-FailedRelease} = $readFailed
}

# A release moves every published library's API changes to its shipped list.
$sample = Join-Path ([IO.Path]::GetTempPath()) ([IO.Path]::GetRandomFileName())
try {
  $null = New-Item -ItemType Directory -Path $sample
  Assert-Rejection { Assert-ApiShipped $sample } '*No library has public API lists*'
  foreach ($name in @('Ready', 'Draft')) {
    $library = (New-Item -ItemType Directory -Path "$sample/family/src/$name").FullName
    $packable = ($name -eq 'Ready').ToString().ToLowerInvariant()
    "<Project><PropertyGroup><IsPackable>$packable</IsPackable></PropertyGroup></Project>" |
      Set-Content "$library/$name.csproj"
    '#nullable enable', 'b', 'C.Old() -> void', 'c' | Set-Content "$library/PublicAPI.Shipped.txt"
    '#nullable enable', '*REMOVED*C.Old() -> void', 'B', 'a' | Set-Content "$library/PublicAPI.Unshipped.txt"
  }
  Assert-Rejection { Assert-ApiShipped $sample } '*ship the API changes in Ready.'
  $libraries = @(Get-UnshippedLibrary $sample)
  if ($libraries.Name -cne 'Ready') { throw "A release must not ship the API of a library in development." }
  if ((Move-ApiList $libraries[0].FullName) -ne 3) { throw 'Expected three API changes.' }
  Assert-ApiShipped $sample
  $list = (Get-Content "$sample/family/src/Ready/PublicAPI.Shipped.txt") -join ' '
  if ($list -cne '#nullable enable a B b c') { throw "Unexpected shipped list: $list" }
  Assert-Rejection {
    '#nullable enable', '*REMOVED*missing' | Set-Content "$sample/family/src/Ready/PublicAPI.Unshipped.txt"
    Move-ApiList $libraries[0].FullName
  } '*removes an API that*does not list: *missing'
} finally {
  if (Test-Path -LiteralPath $sample) { Remove-Item -LiteralPath $sample -Recurse }
}

$repository = Get-RepositoryVersion
Assert-RepositoryVersion $repository
Assert-Rejection { Assert-RepositoryVersion '99.0.0' } "*repository version is $repository, not 99.0.0*"
Assert-Rejection {
  Get-ReleasePackage -Directory $PSScriptRoot -Version '99.0.0' -Commit 'fixture'
} '*repository version is*'
$pins = @(Get-PackagePin)
if ($pins.Count -lt 4 -or $pins[0].Include -cne "$id.Abstractions") {
  throw 'Expected every package, dependencies first.'
}
foreach ($entry in @("$id 1.0.0", "$id `$(Version)", 'Other $(IndelviVersion)')) {
  $name, $version = $entry.Split(' ')
  $contract = [xml]"<Project><ItemGroup><PackageVersion Include='$name' Version='$version' /></ItemGroup></Project>"
  Assert-Rejection { Get-PackagePin $contract } '*to the repository version*'
}

# Packages compare by what they deliver. Packing metadata and a feed's repository signature do not count.
function Get-PackageFixture {
  param([hashtable] $Entries)
  $stream = [IO.MemoryStream]::new()
  $archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create, $true)
  try {
    foreach ($entry in $Entries.GetEnumerator()) {
      $writer = [IO.StreamWriter]::new($archive.CreateEntry($entry.Key).Open())
      try { $writer.Write($entry.Value) } finally { $writer.Dispose() }
    }
  } finally { $archive.Dispose() }
  return $stream.ToArray()
}

# A package whose data needs a notice must contain it.
$speechPackage = @{ 'Indelvi.Speech.nuspec' = $speechManifest; 'THIRD-PARTY-NOTICES.txt' = 'notice' }
foreach ($name in @('LICENSE', 'README.md', 'lib/net11.0/Indelvi.Speech.dll', 'lib/net11.0/Indelvi.Speech.xml')) {
  $speechPackage[$name] = 'fixture'
}
$directory = Join-Path ([IO.Path]::GetTempPath()) ([IO.Path]::GetRandomFileName())
$null = New-Item -ItemType Directory $directory
try {
  $path = "$directory/Indelvi.Speech.$next"
  $assert = {
    [IO.File]::WriteAllBytes("$path.nupkg", (Get-PackageFixture $speechPackage))
    $expected = @{ Id = 'Indelvi.Speech'; Versions = $versions; Dependencies = "$id.Abstractions"; Commit = 'fixture' }
    Assert-Package -Directory $directory @expected
  }
  $symbols = @{ 'Indelvi.Speech.nuspec' = $speechManifest; 'lib/net11.0/Indelvi.Speech.pdb' = 'symbols' }
  $checkSymbols = {
    [IO.File]::WriteAllBytes("$path.snupkg", (Get-PackageFixture $symbols))
    & $assert
  }
  & $checkSymbols
  $speechPackage.Remove('THIRD-PARTY-NOTICES.txt')
  Assert-Rejection $assert '*Missing package entries: THIRD-PARTY-NOTICES.txt*'
  $speechPackage['THIRD-PARTY-NOTICES.txt'] = ''
  Assert-Rejection $assert '*Expected a nonempty THIRD-PARTY-NOTICES.txt*'
  $speechPackage['THIRD-PARTY-NOTICES.txt'] = 'notice'
  foreach ($extra in @('build/Indelvi.Speech.targets', 'settings.json', 'lib/net11.0/Indelvi.Other.dll')) {
    $speechPackage[$extra] = 'unexpected'
    Assert-Rejection $assert "*Unexpected package entry $extra*"
    $speechPackage.Remove($extra)
  }
  # The same file names can occur in a symbol archive from another build.
  $symbols['Indelvi.Speech.nuspec'] = $speechManifest.Replace($next, $prior)
  Assert-Rejection $checkSymbols '*Unexpected package identity for Indelvi.Speech*'
  $symbols['Indelvi.Speech.nuspec'] = $speechManifest.Replace('commit="fixture"', 'commit="other"')
  Assert-Rejection $checkSymbols '*Unexpected repository or source revision for Indelvi.Speech*'
  $symbols['Indelvi.Speech.nuspec'] = $speechManifest
  $symbols['source.cs'] = 'source'
  Assert-Rejection $checkSymbols '*Unexpected package entry source.cs*'
} finally { Remove-Item -LiteralPath $directory -Recurse }

$content = @{ "$id.nuspec" = 'manifest'; "lib/net11.0/$id.dll" = 'assembly' }
$packed = $content + @{ '[Content_Types].xml' = 'a'; 'package/services/metadata/core-properties/1.psmdcp' = 'b' }
$signed = $content + @{
  '[Content_Types].xml' = 'c'
  'package/services/metadata/core-properties/2.psmdcp' = 'd'
  '.signature.p7s' = 'signature'
}
$changed = $content + @{ "lib/net11.0/$id.xml" = 'documentation' }
$local = Join-Path ([IO.Path]::GetTempPath()) "$([IO.Path]::GetRandomFileName()).nupkg"
[IO.File]::WriteAllBytes($local, (Get-PackageFixture $packed))
try {
  $same = { param($Entries) Test-SamePackage ([IO.MemoryStream]::new((Get-PackageFixture $Entries))) 'fixture' $local }
  if (!(& $same $signed)) { throw 'A repository signature or new packing metadata must not count as a change.' }
  if ((& $same $changed) -or (& $same @{})) { throw 'Different or missing contents must count as a change.' }
  # A linguistic comparison can ignore a soft hyphen in an otherwise identical path.
  $renamed = @{ "$id.nuspec" = 'manifest'; "lib/net11.0/$id.`u{00ad}dll" = 'assembly' }
  if (& $same $renamed) { throw 'Package entry names must match exactly.' }
  Assert-Rejection { Test-SamePackage ([IO.MemoryStream]::new()) 'empty' $local } '*Cannot read empty as a package*'

  # Exercise the real inventory and retry logic against in-memory NuGet responses.
  $feed = Get-PackageFeed
  if ($feed.Source -cne 'https://f.feedz.io/indelvi/indelvi-dotnet/nuget/index.json') { throw 'Unexpected feed.' }
  $responses = @{}
  function Get-FeedResponse {
    param([hashtable] $Feed, [string] $Resource)
    if ($Feed.Packages -cne 'https://f.feedz.io/indelvi/indelvi-dotnet/nuget/v3/packages') { throw 'Unexpected feed.' }
    if (!$responses.ContainsKey($Resource)) { return @{ StatusCode = 404 } }
    $response = $responses[$Resource]
    if ($response.ContainsKey('Bytes')) { $response.RawContentStream = [IO.MemoryStream]::new($response.Bytes) }
    return $response
  }
  $packages = @(
    [pscustomobject]@{ Id = $id; Path = $local }
    [pscustomobject]@{ Id = "$id.Numerics"; Path = $local }
  )
  $plan = { Get-UploadPlan -Feed $feed -Packages $packages -Version $next }
  if ((@(& $plan).Id -join ',') -cne "$id,$id.Numerics") { throw 'Incorrect upload order.' }
  $index = 'indelvi.observations/index.json'
  $responses[$index] = @{ StatusCode = 401 }
  Assert-Rejection $plan '*HTTP 401*'
  $responses[$index] = @{ StatusCode = 200; Content = '{"versions":[]}' }
  Assert-Rejection $plan '*Invalid version list*'
  $responses[$index] = @{ StatusCode = 200; Content = '{"versions":"1.1.0-preview.1"}' }
  Assert-Rejection $plan '*Invalid version list*'
  $responses[$index] = @{ StatusCode = 200; Content = '{"versions":["1.1.0-preview.1"]}' }
  $file = "indelvi.observations/$next/indelvi.observations.$next.nupkg"
  Assert-Rejection $plan '*Cannot download*HTTP 404*'
  $responses[$file] = @{ StatusCode = 200; Bytes = (Get-PackageFixture $changed) }
  Assert-Rejection $plan '*on the feed with different contents*'
  Assert-Rejection { Wait-FeedPackage $feed $packages[0] $next -DelaySeconds 0 } '*different contents*'
  $responses[$file].Bytes = Get-PackageFixture $signed
  $remaining = @(& $plan)
  if ($remaining.Count -ne 1 -or $remaining[0].Id -cne "$id.Numerics") {
    throw 'Retry must skip only the same contents.'
  }
  if ((Format-UploadPlan $remaining 2) -cne "Packages to publish: 1 of 2, in this order: $id.Numerics") {
    throw 'Incorrect summary of a partial release.'
  }
  Wait-FeedPackage $feed $packages[0] $next -DelaySeconds 0
  Assert-Rejection { Wait-FeedPackage $feed $packages[1] $next -DelaySeconds 0 } '*did not appear on the feed*'
  # A rerun after every package was pushed still has to reach the symbols.
  $responses['indelvi.observations.numerics/index.json'] = $responses[$index]
  $responses["indelvi.observations.numerics/$next/indelvi.observations.numerics.$next.nupkg"] = $responses[$file]
  $remaining = @(& $plan)
  if ($remaining.Count -or (Format-UploadPlan $remaining 2) -cne 'Packages to publish: 0 of 2') {
    throw 'Retry must accept a release that is already complete.'
  }
} finally {
  Remove-Item -LiteralPath $local
}

# The publish job accepts only the bundle that validation wrote. Two small packages stand in for the real ones.
function Get-RepositoryVersion { return $next }
function Get-PackagePin {
  foreach ($name in "$id.Abstractions", $id) {
    ([xml]"<PackageVersion Include='$name' BaselineVersion='$prior' />").DocumentElement
  }
}
$notes = "See $url/releases/tag/v$next for the changes in this release."
function Get-BundleManifest {
  param([string] $Name, [string] $Dependency)
  return "<package><metadata><id>$Name</id><version>$next</version><releaseNotes>$notes</releaseNotes>" +
    "<repository commit='fixture' url='$url' /><dependencies><group>$Dependency</group></dependencies>" +
    '</metadata></package>'
}
$bundled = @{
  "$id.Abstractions" = Get-BundleManifest "$id.Abstractions" "<dependency id='Axiotypic.Values' version='1.0.0' />"
  $id = Get-BundleManifest $id "<dependency id='$id.Abstractions' version='$next' />"
}
$bundle = Join-Path ([IO.Path]::GetTempPath()) ([IO.Path]::GetRandomFileName())
$write = {
  $null = New-Item -ItemType Directory $bundle -Force
  Remove-Item "$bundle/*" -Recurse
  foreach ($entry in $bundled.GetEnumerator()) {
    $path = "$bundle/$($entry.Key).$next"
    [IO.File]::WriteAllBytes("$path.nupkg", (Get-PackageFixture @{ "$($entry.Key).nuspec" = $entry.Value }))
    [IO.File]::WriteAllBytes("$path.snupkg", (Get-PackageFixture @{ 'fixture.pdb' = 'symbols' }))
  }
  Write-ReleaseBundle -Directory $bundle -Version $next -Commit 'fixture'
}
$read = { Read-ReleaseBundle -Directory $bundle -Version $next -Commit 'fixture' -Digest $digest }
try {
  $digest = & $write
  if (((& $read).Id -join ' ') -cne "$id.Abstractions $id") { throw 'Expected both packages, dependencies first.' }
  Assert-Rejection {
    Get-ReleasePackage -Directory $bundle -Version $next -Commit 'other'
  } '*Unexpected identity or source revision*'
  Set-Content "$bundle/extra.txt" 'extra'
  Assert-Rejection $read '*Unexpected release artifact contents*'
  Remove-Item "$bundle/extra.txt"

  $symbols = "$bundle/$id.$next.snupkg"
  Add-Content $symbols 'changed'
  Assert-Rejection $read '*Release files differ from validation*'
  Remove-Item $symbols
  $null = New-Item -ItemType Directory $symbols
  Assert-Rejection $read "*Expected a regular file for $id.$next.snupkg*"
  # Windows lets only an administrator or a developer create a symbolic link.
  if (!$IsWindows) {
    Remove-Item $symbols
    $null = New-Item -ItemType SymbolicLink $symbols -Target "$bundle/$id.Abstractions.$next.snupkg"
    Assert-Rejection $read "*Expected a regular file for $id.$next.snupkg*"
  }

  $digest = & $write
  Add-Content "$bundle/SHA256SUMS" 'changed'
  Assert-Rejection $read '*checksum list differs from validation*'

  $valid = $bundled[$id]
  foreach ($text in @("<id>$id<", '<id>Other<'), @("<version>$next<", "<version>$prior<")) {
    $bundled[$id] = $valid.Replace($text[0], $text[1])
    Assert-Rejection $write "*Unexpected identity or source revision for $id*"
  }
  foreach ($text in "<releaseNotes>$($notes.Replace($next, $prior))</releaseNotes>", '') {
    $bundled[$id] = $valid.Replace("<releaseNotes>$notes</releaseNotes>", $text)
    Assert-Rejection $write "*The release notes of $id must be: $notes*"
  }
  # Each package depends on this release's packages, and only on those that are published before it.
  $bundled[$id] = $valid.Replace("version='$next'", "version='$prior'")
  Assert-Rejection $write "*Pin $id.Abstractions before $id and check its version*"
  $bundled[$id] = $valid.Replace("id='$id.Abstractions'", "id='$id.Exchange'")
  Assert-Rejection $write "*Pin $id.Exchange before $id and check its version*"
} finally { Remove-Item -LiteralPath $bundle -Recurse }
Write-Output 'Release rule checks passed.'

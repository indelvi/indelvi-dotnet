#Requires -Version 7.2
# Check that the checkout can be released, and print its version. The commit must be on main or, for a fix to an older
# line, on that line's branch, such as release/0.3. A tag run needs the tag v<version> on that commit. A run without a
# tag rehearses the version that the branch declares.
[CmdletBinding()]
param([string] $Tag)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/PackageRelease.ps1"

Push-Location "$PSScriptRoot/../.."
try {
  $version = Get-RepositoryVersion
  if ($Tag -and $Tag -cne (Get-ReleaseTag $version)) {
    throw "The tag $Tag does not match $version in eng/Version.props."
  }

  $commit = git rev-parse --verify HEAD
  if ($LASTEXITCODE) { throw 'A release requires a Git checkout.' }
  $branch = "release/$(Get-VersionLine $version)"
  $isOnMain = Test-RemoteBranch main
  if (!$isOnMain -and !(Test-RemoteBranch $branch)) {
    throw "Release a commit on main, or on $branch for a fix to that line."
  }

  if ($Tag) {
    Assert-TagCommit $Tag $commit
    # A rerun can check out an old event ref. The checkout keeps no credentials, so ask the API whether the tag
    # has moved, with the job's read-only token.
    $local = git rev-parse --verify "refs/tags/$Tag"
    $remote = gh api "repos/$env:GITHUB_REPOSITORY/git/ref/tags/$Tag" --jq .object.sha
    if ($LASTEXITCODE -or $remote -cne $local) { throw "$Tag was deleted or moved." }
  }

  $tags = @(git tag --list)
  if ($LASTEXITCODE) { throw 'Cannot list the release tags.' }
  $others = @($tags | Where-Object { $_ -cne $Tag })
  if ($isOnMain) { Assert-VersionAdvance $version $others } else { Assert-VersionFix $version $others }

  Assert-ApiShipped

  Write-Output "Releasing $version from $commit"
  if ($env:GITHUB_OUTPUT) {
    $position = Get-ReleasePosition $version $others
    $latest = $position.IsLatest ? 'true' : 'false'
    "version=$version", "previous=$($position.Previous)", "latest=$latest" >> $env:GITHUB_OUTPUT
  }
} finally {
  Pop-Location
}

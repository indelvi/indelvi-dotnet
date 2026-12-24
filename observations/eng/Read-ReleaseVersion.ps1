#Requires -Version 7.2
# Check that the checkout can be released, and print its version. A tag run needs the tag v<version> on a commit
# on main. A run without a tag rehearses the version that main declares.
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
  git merge-base --is-ancestor HEAD refs/remotes/origin/main
  if ($LASTEXITCODE) { throw 'Release a commit on main.' }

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
  Assert-VersionAdvance $version @($tags | Where-Object { $_ -cne $Tag })

  Assert-ApiShipped

  Write-Output "Releasing $version from $commit"
  if ($env:GITHUB_OUTPUT) { "version=$version" >> $env:GITHUB_OUTPUT }
} finally {
  Pop-Location
}

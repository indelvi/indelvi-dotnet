# Versioning and releases

Every Indelvi package shares one version, and a release publishes all of them together to a public feed on
feedz.io. This page sets out how the version changes, how pre-releases work and how to publish a release. It follows
the same policy as [Axiotypic's packages](https://github.com/axiotypic/axiotypic-dotnet/blob/main/docs/versioning.md).

## One version

- [`eng/Version.props`](../eng/Version.props) holds the version, `IndelviVersion`. Every project takes it. No
  project or family sets its own.
- A release publishes every package at that version, including packages that have not changed. Packages with the
  same version were built and tested together.
- Reference every Indelvi package at the same version. Mixing versions is not supported.
- A library that is not ready to ship sets `IsPackable` to `false`. When it ships, it takes the current version.

## Version numbers

Versions follow [Semantic Versioning 2.0.0](https://semver.org/spec/v2.0.0.html): `MAJOR.MINOR.PATCH`, with an
optional pre-release label and no build metadata. Each release increments the last release's version by the most
significant change in any package since then.

| Change in any package | Before 1.0.0 | From 1.0.0 |
| --- | --- | --- |
| A breaking change | Increment MINOR | Increment MAJOR |
| A new feature or API that is backward compatible | Increment MINOR | Increment MINOR |
| Fixes only | Increment PATCH | Increment PATCH |

A change is breaking when code that builds and runs against the last release could fail to build, fail to run or
behave differently from its documentation. Examples include:

- removing or renaming a public type or member, or changing its signature;
- changing documented behavior, other than to fix a defect;
- dropping a target framework, or moving a dependency to a new major version;
- changing a stored or exchanged format so that existing data no longer reads or means something else. Compact JSON,
  the binding manifest, derived identifiers and repeatable hashes are all stored by applications.

Each library [lists its public API](../README.md#public-api-lists), so every API change shows in its pull request.
.NET package validation also compares each package with the last release and fails on an API break. The
[release checks](measurement-plan.md#release-checks) describe the baselines.

[Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/) record the size of each change. `feat`
means a new feature, `fix` and `perf` mean a fix, and `!` after the type or a `BREAKING CHANGE:` footer means a
breaking change. The most significant commit since the last release decides the next version.

Before 1.0.0 the APIs are still settling, so a breaking change only increments MINOR. It is still marked and
described in the release notes.

Only the latest release is supported, and most fixes go into the next one. When a fix cannot wait for callers to take
a new MINOR or MAJOR version, the maintainers can [release it for an older line](#fix-an-older-line). A line is the
releases that share a MAJOR and MINOR version, such as 0.3.

## Pre-releases

A pre-release lets people try a release before it is final. Its version is the version of the release it leads to,
followed by one of two labels.

| Label | Meaning | Example |
| --- | --- | --- |
| `preview.N` | Work in progress. Any new API may still change or be removed. | `0.4.0-preview.1` |
| `rc.N` | Release candidate. The release is complete, and only fixes may follow. | `0.4.0-rc.1` |

- `N` starts at 1 for each label and increments by one with each pre-release. Versions sort by the rules of
  Semantic Versioning: `0.4.0-preview.2` < `0.4.0-preview.10` < `0.4.0-rc.1` < `0.4.0`.
- The publish workflow rejects any other label, such as `alpha`, `beta` or `dev`.
- Previews and release candidates are optional. A release can follow the last release directly.
- If a pre-release series needs a larger increment, continue with the larger version. For example, after
  `0.3.1-preview.2`, a new feature leads to `0.4.0-preview.1`.
- Pre-releases go to the same feed. NuGet ignores them unless a consumer asks for one, with `--prerelease` or a
  pre-release version in a reference.
- A stable package never depends on a pre-release package, including one of Axiotypic's. The release checks enforce
  this.
- Pre-releases have no support once their release is out. There are no nightly or per-commit packages. To try
  `main`, build it from source.

## Publish a release

1. Open a pull request titled `chore: release <version>`. In it, set `IndelviVersion` in `eng/Version.props`, and
   run `./observations/eng/Move-UnshippedApi.ps1` to move every published library's API changes to its
   [shipped list](../README.md#public-api-lists). Merge it into `main`.
2. Optionally, rehearse the release. In Actions, run **Publish** from `main`. The run makes every check, validates
   and stages every package and compares them with the feed, but pushes nothing.
3. Tag the merge commit `v<version>` and push the tag:

   ```shell
   git tag -a v<version> -m <version>
   git push origin v<version>
   ```

   Only an organization owner can push a `v*` tag, and the repository's rules stop everyone from moving or deleting
   one. Check the version and the commit before you push.

4. Check the [Publish workflow](../.github/workflows/publish.yml). It checks that the tag is on `main`, matches
   `eng/Version.props`, advances past every earlier release and leaves no unshipped API changes. It
   [builds and tests the solution](../.github/workflows/platforms.yml) on x64 Linux and Windows,
   [validates every package](measurement-plan.md#validate-the-packages) against its last release, and runs the
   standalone consumers and the C# and F# guide examples, all on the tagged commit. **CI** and **Platforms** make
   these checks each night too, so check their last runs before you tag.

   When everything passes, it pushes the packages to feedz.io in dependency order, checks each one on the feed and
   pushes their symbols. A verification job then restores every package anonymously from the feed and runs the
   consumers again. Last, it creates a GitHub release with generated notes, marked as a pre-release for a
   pre-release version. Every package's release notes link to that page.
5. Edit the GitHub release to describe breaking changes and how to upgrade.
6. In a follow-up pull request, set the `BaselineVersion` of every package in the
   [consumer pins](../observations/test/PackageConsumers/Directory.Packages.props) to the new version, and add one to
   a package that this release was the first to include. Delete each `CompatibilitySuppressions.xml`.

The follow-up pull request must cover every package, including one that was new in the release and has no
`BaselineVersion` yet. Until it merges, CI warns that packages are compared with an older API or not at all. The
next release pull request [fails without it](measurement-plan.md#validate-the-packages).

The `release` environment holds the `FEEDZ_PUBLISH_TOKEN` secret and accepts only `v*` tags. Only the job that pushes
the packages uses that environment.

### Fix an older line

A fix to an older line increments PATCH, such as from `0.3.0` to `0.3.1` after `0.4.0` is out. The version need only be
later than the others in its line. A new feature or a breaking change is never released this way.

1. Fix `main` first, unless `main` no longer has the problem.
2. If the line has no branch yet, create one from its last release and push it:

   ```shell
   git push origin 'v0.3.0^{commit}:refs/heads/release/0.3'
   ```

   The line has no branch until it needs a fix. An organization owner can protect it with the same rules as `main`.
3. Open a pull request to that branch. Cherry-pick the fix, and set every `BaselineVersion` to the line's last release,
   as the follow-up pull request of a release does.
4. [Publish it](#publish-a-release) in the same way, with `release/0.3` in place of `main`. The workflow accepts the tag
   only if the line's first release came from `main` and the version is later than every other in the line. The GitHub
   release is not marked as the latest.

A tag runs the workflow and the release rules of its own commit. The branch of a line that began before 0.4.0 has the
older rules, which accept only `main`, so first cherry-pick the change that added this section.

On the branches of the 0.4 line and earlier ones, the publish script also refuses a rehearsal from any branch but
`main`. This does not affect a tag. To rehearse there, include the later script in the pull request to the branch:

```shell
git restore --source da3c42a observations/eng/Publish-Packages.ps1
```

The next release from `main` must still be later than every release, including the fixes to older lines. If a line is
fixed while `main` still declares that line's version, the next release from `main` takes the fix as its baseline.

### Recover from a failed release

- Nothing is pushed until every check passes. If a run fails before the push, fix the problem and release a new
  version. The failed tag can stay. In the next release's pull request, add the failed version to `FailedReleases` in
  the [consumer pins](../observations/test/PackageConsumers/Directory.Packages.props), so that the package checks do
  not take it as the last release.
- A tag for the wrong version cannot always stay, because each release must advance past every `v<version>` tag. For
  example, `v0.4.0-preview5` sorts after `v0.4.0-preview.5` and blocks the rest of that preview series. Remove a tag
  that blocks the next version.
- Only an organization owner can remove a tag. In the repository's settings, under Rules, disable the
  **immutable tags** ruleset, delete the tag and enable the ruleset again. Do this only for a tag whose run pushed
  nothing.
- If the push fails partway, rerun the failed jobs on the same run. The rerun reuses the staged archives, skips each
  package that is already on the feed with the same contents and pushes the rest. A package on the feed with
  different contents stops the run before anything else is pushed.
- Once a package is on the feed, never move or delete its tag, and never delete or replace the package. If a
  published version is broken, release a fixed version. Unlist the broken one on feedz.io only if using it causes
  harm. Unlisting hides a version from searches, but projects that reference it still restore.

## Use the feed

The feed is public and needs no sign-in:

```text
https://f.feedz.io/indelvi/indelvi-dotnet/nuget/index.json
```

Add it to your `NuGet.config` with package source mapping, so that only Indelvi packages come from it. The packages
depend on Axiotypic's, which come from Axiotypic's feed:

```xml
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
    <add key="axiotypic" value="https://f.feedz.io/axiotypic/axiotypic-dotnet/nuget/index.json"
         protocolVersion="3" />
    <add key="indelvi" value="https://f.feedz.io/indelvi/indelvi-dotnet/nuget/index.json" protocolVersion="3" />
  </packageSources>
  <packageSourceMapping>
    <clear />
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
    <packageSource key="axiotypic">
      <package pattern="Axiotypic.*" />
    </packageSource>
    <packageSource key="indelvi">
      <package pattern="Indelvi.*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
```

With central package management, one property keeps every Indelvi package at the same version:

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <IndelviVersion>0.3.0-preview.1</IndelviVersion>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Indelvi.Observations" Version="$(IndelviVersion)" />
    <PackageVersion Include="Indelvi.Observations.Numerics" Version="$(IndelviVersion)" />
  </ItemGroup>
</Project>
```

## Earlier versions

Before `0.3.0-preview.1`, each package had its own version, the Observations family had `observations/v<version>`
release tags, and packages went to GitHub Packages. Version `0.3.0-preview.1` is the first shared version and the
first release on feedz.io. It is higher than every package's last version, so no package's version goes backwards.
Earlier versions remain on GitHub Packages and are not copied to feedz.io:

| Package | Last version on GitHub Packages |
| --- | --- |
| `Indelvi.Observations.Abstractions` | `0.1.0` |
| `Indelvi.Observations` | `0.2.0-preview.1` |
| `Indelvi.Observations.Numerics` | `0.2.0-preview.1` |
| `Indelvi.Observations.EntityFrameworkCore` | `0.2.0` |

`Indelvi.Observations.Exchange` is new in `0.3.0-preview.1`. It holds the bindings, exchange and migration types
that `Indelvi.Observations` `0.2.0-preview.1` included, in the same namespace. To move to feedz.io, change the feed
and reference every Indelvi package at `0.3.0-preview.1` or later, adding the exchange package where code uses those
types.

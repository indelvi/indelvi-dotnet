# indelvi-dotnet

Indelvi's open-source .NET libraries.

**Status:** internal and pre-release. The observation model moves here first, and the repository opens
once the packages it depends on are public. The package names and the licence are not yet agreed, so the
repository has no licence file.

## Families

| Directory | Family |
| --- | --- |
| `observations/` | The measure and observation model, with mappings to FHIR `Observation` and xAPI statements |

A bridge from observations to data frames is proposed. It would reference the observation model and
Axiotypic Numerics.

### Layout of a family

```text
<family>/
  src/<project>/
  test/<project>.Tests/
  <family>.slnf
  Directory.Build.props
```

- **Build properties.** The family's `Directory.Build.props` imports the root one with `GetPathOfFileAbove`
  and sets the family's version.
- **Target frameworks.** Libraries target `$(LibraryTargetFrameworks)` unless the family sets its own.
- **Tests.** Projects named `*.Tests` are test projects. `Directory.Build.targets` sets them up with xUnit v3
  on Microsoft.Testing.Platform.
- **Release tags** take the form `<family>/v<version>`.
- **CI.** Each family's workflow calls `.github/workflows/build.yml` with its solution filter. It runs on
  changes to the family's own paths and to the shared build files.

## Dependencies

The observation model builds on Axiotypic's value packages. Until those are on nuget.org, they come from a
private feed. Add that feed to `NuGet.config` for `Axiotypic.*` only, give CI a credential for it, and remove
both before the repository opens.

## Build and test

You need the .NET SDK version that `global.json` names.

```shell
dotnet build Indelvi.slnx
dotnet test --solution Indelvi.slnx
```

## Rules

- **Public inputs only,** apart from the interim feed above while the repository is internal. Packages come
  from nuget.org. Actions are public and pinned by commit. The SDK is a public release. Add no other
  private feed, package, workflow, URL or internal identifier.
- **Warnings are errors.** All .NET analyzers are on, with the severities in `eng/analyzers.globalconfig`.
  Public APIs need XML documentation.
- **Package versions are central,** in `Directory.Packages.props`.

## Before going public

- Agree the package names and the licence. Add `LICENSE`, and set the package licence, authors and icon.
- Remove the interim feed, so that every build restores from nuget.org alone.
- Make sure fork builds stay isolated from Indelvi's private runners and secrets.
- Add a contribution guide, a security policy and a code of conduct.
- Protect `main`.

# indelvi-dotnet

Indelvi's open-source .NET libraries.

The repository is private while the libraries are in development. The package names are provisional.
Indelvi licenses the code under the [MIT license](LICENSE).

## Families

| Directory | Family |
| --- | --- |
| [Observations](observations/README.md) | Measures, observation values, identifiers, JSON support, Axiotypic exchange and optional Numerics and EF Core adapters |

See the [published Observations packages](docs/measurement-plan.md#package-decisions)
for versions and dependencies on GitHub Packages. The [API guide](docs/observations.md)
covers developmental measures, exchange and cohort analysis. The [F# examples](docs/measurement-fsharp.md)
show measured quantities, and the [migration and release guide](docs/measurement-plan.md)
explains how to adopt the packages and convert existing records.

FHIR and xAPI mappings remain future work.

### Layout of a family

```text
<family>/
  src/<project>/
  test/<project>.Tests/
  <family>.slnf
  Directory.Build.props
```

- **Build properties.** The family's `Directory.Build.props` imports the root one with `GetPathOfFileAbove`
  and sets the family's default version and any package that differs from it.
- **Target frameworks.** Libraries target `$(LibraryTargetFrameworks)` unless the family sets its own.
- **Shared source.** Code that two packages need, but should not publish, goes in `src/Shared` and is
  compiled into each. The packages have separate versions, so one must not use another's internal members.
- **Tests.** Projects named `*.Tests` are test projects. `Directory.Build.targets` sets them up with xUnit v3
  on Microsoft.Testing.Platform. The standalone consumers in `test/PackageConsumers` are plain programs that
  run outside the solution.
- **Release tags** take the form `<family>/v<version>`.
- **CI.** The whole solution builds and runs its tests on Linux. Pull requests that change a family
  or shared build files also run that family's solution filter on Windows.

## Dependencies

Until Axiotypic publishes its packages on nuget.org, `NuGet.config` sends only `Axiotypic.*`
to GitHub Packages. GitHub requires authentication to download these packages. CI uses its read-only
job token during restore.

For a local build, sign in to GitHub CLI with package read access. In PowerShell, set the NuGet
credential for this session before building. Keep it out of files and version control.

```powershell
$env:NuGetPackageSourceCredentials_axiotypic = "Username=$(gh api user --jq .login);Password=$(gh auth token --hostname github.com)"
```

## Build and test

You need the .NET SDK version that `global.json` names, or a later patch of it.

```shell
dotnet build Indelvi.slnx
dotnet test --solution Indelvi.slnx
```

CI also [validates the Observations packages](docs/measurement-plan.md#release-checks)
against each package's published API and runs standalone consumers, including a trimmed application.
Use a checkout with full history, the release tags and PowerShell 7.2 or later.

```powershell
git fetch origin --tags
./observations/eng/Test-PackageChecks.ps1
./observations/eng/Validate-Packages.ps1 -CheckOnly
```

To publish to GitHub Packages, follow the [Observations publishing guide](docs/measurement-plan.md#publish-to-github-packages).
The manual workflow defaults to a dry run. Pushing a tag alone never publishes a package.

## Spelling and lint

CI also checks spelling, Markdown, YAML and PowerShell. You need Node.js 22.18 or later, [pnpm](https://pnpm.io)
and PowerShell 7.4 or later.

```shell
pnpm install
pnpm lint
```

| Command | Checks | Configuration |
| --- | --- | --- |
| `pnpm lint:spelling` | Every text file, with [CSpell](https://cspell.org) | `cspell.yaml`, `spelling.dic` |
| `pnpm lint:markdown` | Markdown, with [markdownlint](https://github.com/DavidAnson/markdownlint-cli2) | `.markdownlint-cli2.yaml` |
| `pnpm lint:yaml` | Workflows and settings, with [eslint-plugin-yml](https://ota-meshi.github.io/eslint-plugin-yml/) | `eslint.config.mjs` |
| `pnpm lint:powershell` | Scripts, with [PSScriptAnalyzer](https://github.com/PowerShell/PSScriptAnalyzer) | `PSScriptAnalyzerSettings.psd1` |

`pnpm fix:markdown` and `pnpm fix:yaml` correct what they can. The first PowerShell run downloads the pinned
analyzer to `artifacts/tools`.

Use US English in code, comments and documentation. Keep another package's own spelling in its names, such as
Axiotypic's `VariableCatalogue`. Add a correctly spelled name or domain term to `spelling.dic`, which Visual
Studio reads too. Add a keyword, tool name or file type to `cspell.yaml`.

## Rules

- **Public inputs only,** apart from the interim feed above while the repository is private. Packages come
  from nuget.org, and the lint tools from the npm registry and the PowerShell Gallery. Actions are public
  and pinned by commit. The SDK is a public release. Add no other private feed, package, workflow, URL or
  internal identifier.
- **Warnings are errors.** All .NET analyzers are on, with the severities in `eng/analyzers.globalconfig`.
  The code-style rules in `.editorconfig` are warnings too, so the build fails on a missing brace, a badly
  named field or a missing license header. Public APIs need XML documentation.
- **Formatting follows `.editorconfig`.** Run `dotnet format Indelvi.slnx` before you push. It fixes most style
  violations as well as the layout. Run it again if the build still reports some, because one fix can block
  another. CI fails if it would change anything.
- **Package versions are central,** in `Directory.Packages.props`.
- **Collections are read-only interfaces.** A public member returns a list as `IReadOnlyList<T>`, a set as
  `IReadOnlySet<T>` and a map as `IReadOnlyDictionary<TKey, TValue>`, over an object that callers cannot
  modify. The interface hides the implementation, and unlike `ImmutableArray<T>` it has no default value
  that throws. The exception is the `All` property of an enumerated value, which keeps
  `IReadOnlyCollection<T>` because Axiotypic's `IEnumeratedValue<T>` declares it.

## Before going public

- Confirm the package names and choose an icon.
- Remove the interim feed and the CI package credential once every dependency is on nuget.org.
- Make sure fork builds stay isolated from Indelvi's private runners and secrets.
- Add a contribution guide, a security policy and a code of conduct.
- Protect `main`.

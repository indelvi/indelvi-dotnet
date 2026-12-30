# indelvi-dotnet

Indelvi's open-source .NET libraries.

The libraries are in development, and the package names are provisional.
Indelvi licenses the code under the [MIT license](LICENSE).

## Families

| Directory | Family |
| --- | --- |
| [Observations](observations/README.md) | Measures, observation values, identifiers, JSON support, Axiotypic exchange and optional Numerics and EF Core adapters |
| [Speech](speech/README.md) | International Phonetic Alphabet symbols, speech sounds, transcriptions, English phonemes and an optional EF Core adapter |
| [Elements](elements/README.md) | Identifiers and labels for words, sentences, checklist items and signs, and shapes for observations about them |

See the [Observations package guide](docs/measurement-plan.md#package-decisions)
for the dependencies of each Observations package. The [API guide](docs/observations.md)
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
  README.md
```

- **README.** Every package in the family includes the family's `README.md`.
- **Build properties.** The root `Directory.Build.props` sets up every project. A family that needs settings of
  its own adds a `Directory.Build.props` that imports the root one with `GetPathOfFileAbove`. It never sets a
  version, because every package has the [repository version](#versions).
- **Target frameworks.** Libraries target `$(LibraryTargetFrameworks)` unless the family sets its own.
- **Shared source.** Code that two packages need, but should not publish, goes in `src/Shared` and is
  compiled into each. NuGet can restore different versions of two packages, so one must not use another's
  internal members.
- **Tests.** Projects named `*.Tests` are test projects. `Directory.Build.targets` sets them up with xUnit v3
  on Microsoft.Testing.Platform. The standalone consumers in `test/PackageConsumers` are plain programs that
  run outside the solution.
- **CI.** [CI](.github/workflows/ci.yml) runs the solution's tests on arm64 Linux, the lint and the package checks,
  for every pull request and commit on `main` and each night. [Platforms](.github/workflows/platforms.yml) runs the
  tests on Windows for a pull request that changes code, and on Windows and x64 Linux each night and before a
  release. A new family needs no workflow of its own.

## Versions

Every package has the version in [`eng/Version.props`](eng/Version.props), and each release publishes all of
them to Indelvi's public feed on feedz.io, `https://f.feedz.io/indelvi/indelvi-dotnet/nuget/index.json`. Versions
follow Semantic Versioning, with `preview.N` and `rc.N` pre-releases. Each release has the tag `v<version>`.
See [versioning and releases](docs/versioning.md) for the policy and the release steps.

## Dependencies

The libraries depend on Axiotypic's packages, from Axiotypic's public feed,
`https://f.feedz.io/axiotypic/axiotypic-dotnet/nuget/index.json`. `NuGet.config` sends only `Axiotypic.*` there
and everything else to nuget.org. Neither feed needs credentials. Axiotypic releases every package at one version,
so `Directory.Packages.props` references them all at `AxiotypicVersion`.

## Build and test

You need the .NET SDK version that `global.json` names, or a later patch of it.

```shell
dotnet build Indelvi.slnx
dotnet test --solution Indelvi.slnx
```

The solution tests include shared value contracts and C# compilation tests in
[`ConsumerCompilationTests`](elements/test/Indelvi.Elements.Observations.Tests/ConsumerCompilationTests.cs).
Each invalid expression has a valid counterpart and an expected diagnostic. Add cases there when changing
conversions, equality operators, overloads or recording constraints. The guide checks below compile the F#
examples and check that the compiler rejects mismatched units, identifiers, symbols and recording types.

Libraries in other languages copy the JSON and identifiers in the
[shared cases](elements/test/Indelvi.Elements.Observations.Tests/SharedCases/README.md). Add a case there
when you add a measure type or change what a reader accepts. They also copy the
[shared speech sounds](speech/test/Indelvi.Speech.Tests/SharedCases/README.md). Add each new symbol, sound and
phoneme there.

CI also [validates every package](docs/measurement-plan.md#release-checks) against its last release,
runs standalone consumers and tests the C# and F# examples in the guides.
Use a checkout with full history, the release tags and PowerShell 7.2 or later.

```powershell
git fetch origin --tags
./observations/eng/Test-PackageChecks.ps1
./observations/eng/Validate-Packages.ps1 -CheckOnly
./observations/eng/Test-GuideExamples.ps1
```

To publish to the feed, follow the [release steps](docs/versioning.md#publish-a-release). Pushing the tag
`v<version>` publishes. A manual run of the workflow from `main` rehearses the release and pushes nothing.

### Public API lists

Each published library lists its public API in two files beside its project. The build fails when the code and the
lists differ, so every API change shows in the pull request.

- `PublicAPI.Shipped.txt` lists the API of the last release.
- `PublicAPI.Unshipped.txt` lists the changes since then.

To add an API, write the code, then record it. The build may fail with RS0016 until you run the second command. If
several libraries changed, repeat both commands until the build succeeds.

```shell
dotnet build Indelvi.slnx
dotnet format analyzers Indelvi.slnx --diagnostics RS0016 --include-generated
```

To remove a shipped API, copy its line to `PublicAPI.Unshipped.txt` and put `*REMOVED*` in front of it. A new name,
type or nullability is a removal and an addition, and so is a renamed parameter. These changes can break callers, so
explain them in the pull request. To remove an API that has not shipped, delete its line. A library that sets
`IsPackable` to `false` needs no lists.

For a new value that uses Axiotypic's UTF-8 parser, include the type name in the project's
`Utf8Value` items. The build uses [the shared template](eng/ValueText.cs.template) to add overloads
for character and UTF-8 spans that omit the format provider. Cover the type in the family's
`ValueTextTests` and record the overloads in the API list.

## Spelling and lint

CI also checks spelling, Markdown, YAML and PowerShell. You need Node.js 22.18 or later, [pnpm](https://pnpm.io)
and PowerShell 7.4.6 or later.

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

Use US English in code, comments and documentation. Keep another package's own spelling in its names. Add a
correctly spelled name or domain term to `spelling.dic`, which Visual Studio reads too. Add a keyword, tool name or
file type to `cspell.yaml`.

## Rules

- **Public inputs only.** Packages come from nuget.org and Axiotypic's public feed, and the lint tools from
  the npm registry and the PowerShell Gallery. Actions are public and pinned by commit. The SDK is a public
  release. Add no private feed, package, workflow, URL or internal identifier.
- **Warnings are errors.** NuGet audit advisories remain warnings. The build enables the .NET analyzers
  with the severities in `eng/analyzers.globalconfig`.
  The code-style rules in `.editorconfig` are warnings too, so the build fails on a missing brace, a badly
  named field or a missing license header. Public APIs need XML documentation.
- **Formatting follows `.editorconfig`.** Run `dotnet format Indelvi.slnx` before you push. It fixes most style
  violations as well as the layout. Run it again if the build still reports some, because one fix can block
  another. CI fails if it would change anything.
- **Package versions are central,** in `Directory.Packages.props`. The repository's own version is in
  `eng/Version.props`.
- **Collections are read-only interfaces.** A public member returns a list as `IReadOnlyList<T>`, a set as
  `IReadOnlySet<T>` and a map as `IReadOnlyDictionary<TKey, TValue>`, over an object that callers cannot
  modify. The interface hides the implementation, and unlike `ImmutableArray<T>` it has no default value
  that throws. There are two exceptions. The `All` property of an enumerated value keeps
  `IReadOnlyCollection<T>` because Axiotypic's `IEnumeratedValue<T>` declares it. `Phoneme.Allophones` is
  Axiotypic's `ReadOnlyValueSet<T>`, which callers can set with a collection expression.

## Contribute

See the [contribution guide](CONTRIBUTING.md) to report a bug or propose a change. Report a security problem in
private, as the [security policy](SECURITY.md) describes.

## Before 1.0.0

- Confirm the package names and choose an icon.
- Add a code of conduct.

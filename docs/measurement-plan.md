# Adopting and migrating Indelvi observations

The recording, exchange, migration and analysis APIs are implemented. This guide covers
the order in which to adopt them and the checks to make before switching an archive.
See the [API guide](observations.md) for the data model and [F# examples](measurement-fsharp.md)
for measured inputs and reductions.

## Package decisions

These .NET 11 packages are published on GitHub Packages. Applications need read
access to the Indelvi and Axiotypic packages. Configure the two owners' NuGet
sources for `Indelvi.*` and `Axiotypic.*` respectively. For a source build, follow
the [repository restore instructions](../README.md#dependencies).

| Indelvi package | Published version | Use it for |
| --- | --- | --- |
| `Indelvi.Observations.Abstractions` | `0.1.0` | Interfaces, local values and identifiers |
| `Indelvi.Observations` | `0.2.0-preview.1` | Measures, recording and compact JSON |
| `Indelvi.Observations.Exchange` | Not yet published | Bindings, recording of measured quantities, exchange and migration |
| `Indelvi.Observations.Numerics` | `0.2.0-preview.1` | Optional selection, projections, alignment and protocol summaries |
| `Indelvi.Observations.EntityFrameworkCore` | `0.2.0` | Optional persistence converters over the abstractions and EF Core 11.0.1 |

The stable Abstractions and EF Core packages declare `Axiotypic.Values` and
`Axiotypic.Values.Primitives` `0.2.0`. Neither requires the previews. The recording,
exchange and analysis previews declare `0.3.0` for both. These versions can differ from
the [central versions](../Directory.Packages.props) used to build the source tree.

* `Axiotypic.Values` owns units, decimal quantities and exact conversion.
* `Axiotypic.Measurements` and `Axiotypic.Observations` use `0.3.0-preview.1`.
  They own variable definitions, domains, categories, context, missing responses,
  batches, datasets and portable JSON. Only the exchange and analysis packages depend on them.
  In `0.2.0-preview.1`, the recording package holds the exchange and migration types.
* The analysis adapter uses `Axiotypic.Measurements.Numerics` `0.3.0-preview.1` and
  `Axiotypic.Numerics` `0.11.0`. Recording and migration do not require the adapter.
* F# callers can add `Axiotypic.Values.FSharp` `0.3.0` and, for measured reductions,
  `Axiotypic.Numerics.FSharp` `0.11.0`. The F# tests use `FSharp.Core` `11.0.100`.
  The Indelvi libraries expose the same .NET API to both languages.

## Adoption order

| Step | What to verify | Executable examples |
| --- | --- | --- |
| 1. Preserve the local model | Existing IDs, times, numeric discriminators, closed shapes and JSON round trips | [Observations](../observations/test/Indelvi.Observations.Tests/ObservationTests.cs), [shapes](../observations/test/Indelvi.Observations.Tests/ObservationShapeRegistryTests.cs) |
| 2. Register trusted measures | URI, variable revision, procedure, codebook, target scheme and unit agree | [Catalog](../observations/test/Indelvi.Observations.Exchange.Tests/MeasureCatalogTests.cs) |
| 3. Exercise recording and individual exchange | Conversions are exact, scope is independent and unrepresentable results remain available | [Exchange](../observations/test/Indelvi.Observations.Exchange.Tests/ObservationExchangeTests.cs), [F# bindings](../observations/test/Indelvi.Observations.FSharp.Tests/BindingTests.fs) |
| 4. Upgrade readers before writers | Reject incompatible mappings, retain failed positions and rehearse archive conversion | [Batches and datasets](../observations/test/Indelvi.Observations.Exchange.Tests/BatchExchangeTests.cs), [migration](../observations/test/Indelvi.Observations.Exchange.Tests/ObservationMigrationTests.cs) |
| 5. Enable analysis per protocol | Verify exclusions, pairing, expected coverage and denominators | [Cohorts](../observations/test/Indelvi.Observations.Numerics.Tests/CohortTests.cs), [durations](../observations/test/Indelvi.Observations.Numerics.Tests/DurationTests.cs), [trials](../observations/test/Indelvi.Observations.Numerics.Tests/TrialTests.cs) |

Keep existing local readers and writers in place until the replacement passes these
checks. A project that only records local answers can stop after step 1. Registering
a measure does not rewrite observations or migrate a database.

For EF Core, verify that the column preserves the actual decimal precision and scale.
Retain null for missing answers. A valid zero, false or Never is data. Test compiled
models with the chosen sentinels and database constraints. See the
[EF Core guide](../observations/README.md#store-values-with-entity-framework-core).

## Binding manifest

The shared dataset carries definitions and observations. A separate
[`BindingManifest`](../observations/src/Indelvi.Observations.Exchange/BindingManifest.cs)
records how to interpret them locally. Build it from trusted registrations with
`BindingManifest.Create(catalog, sourceKey, catalogRevision)`. Use one immutable
positive revision per mapping snapshot within the source.

| Format 1 fields | Purpose |
| --- | --- |
| `format`, `sourceKey`, `catalogueRevision`, `bindings` | Identify the snapshot and list bindings in numeric measure ID order |
| `measureId`, `uri`, `discriminator` | Identify the local measure and JSON shape |
| `definitionKey`, `definitionRevision`, `procedureKey` | Pin the shared variable and administration procedure |
| `extensive`, `aggregation`, optional `aggregationProtocol` | Record extensivity and the descriptive or protocol-specific rule |
| `targetScheme`, `targetType`, `codecRevision` | For targeted bindings only, identify the vocabulary, `integer` or `text` and codec revision 1 |

`WriteAsync` produces the mapping. `VerifyAsync` checks byte and depth limits, rejects duplicate
properties and compares the parsed document against the expected snapshot, including
binding order. It does not authenticate the sender. Keep the local names, statements,
sequence, decoder implementation and protocol documents with the trusted catalog.
The file cannot install a codec or decide whether an attempt qualifies. Format 1 keeps the
spelling `catalogueRevision`, although the property is `CatalogRevision`.

Default `descriptive` bindings retain their existing format 1 representation. For
`disjointDurations` or `disjointTrials`, supply the protocol key and issue a new
catalog revision. Upgrade readers before sending that mapping. A reader expecting
a descriptive snapshot will reject it. Also revise the mapping when a procedure,
target scheme, codec or shared definition changes. A catalog revision and an
individual variable's definition revision serve different purposes.

## Inventory the archive

Work on one source and historical catalog revision at a time. Preserve a read-only
copy of the declarations, records, scope assignments and protocol evidence. Give
[`ObservationMigration.Inspect`](../observations/src/Indelvi.Observations.Exchange/ObservationMigration.cs)
all declarations, including duplicates. The first declaration appears in `Inventory`
as `Original` alongside the `Status` and any known `Destination`. `StatusCounts` counts
distinct measure IDs. It does not count observations.

| `MigrationStatus` | Meaning and action |
| --- | --- |
| `Compatible` | The ID, URI, closed type, level, extensivity and unit agree. Keep the local answer and validate its export. |
| `Convertible` | An explicit old-to-new ID mapping selects a different duration measure with compatible shape, level and extensivity. Check every value. |
| `Unresolved` | A registration or known source duration unit is missing. Recover the declaration or registration before retrying. |
| `Conflicting` | Examples include inconsistent declarations for one ID, an ID that disagrees with its URI, an incompatible shape or an ambiguous route. Investigate the entire ID. |

The inventory checks representation. Confirm independently which procedure, vocabulary
and units applied historically. The same number could mean seconds or minutes. Changing
the storage unit in place would silently reinterpret every existing answer.

## Preview, write and read back

This complete C# example uses `Indelvi.Observations.Exchange`. Source revision 1 stored seconds.
Destination revision 2 uses a new URI for minutes. The example deliberately exports a
**partial** dataset to show how to retain the rejected position. In a full migration,
resolve every rejection and call `preview.WriteAsync(data, metadata)` with the default policy.

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Indelvi.Observations;

static Measure<Amount> Practice(string unit) => new(
    new Uri("https://example.org/measures/practice-" + unit),
    MeasurementLevel.Ratio, "Practice", "Time spent practicing independently.",
    unit: unit, isExtensive: true);

var seconds = Practice("s");
var minutes = Practice("min");
var binding = MeasureBinding.Duration(minutes, new DefinitionId("practice.duration", 2),
    procedureKey: "independent-v1", maximum: 240m);
var catalog = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding);
var scope = new ExchangeScope("child-7", "timer-1");
var manifest = BindingManifest.Create(catalog, scope.SourceKey, catalogRevision: 2);
var mapping = new Dictionary<MeasureId, MeasureId> { [seconds.Id] = minutes.Id };
var plan = ObservationMigration.Inspect(manifest, 1, [seconds], mapping);

var first = seconds.CreateObservation(new Amount(90m));
var second = seconds.CreateObservation(new Amount(1m));
var preview = plan.DryRun([first, second], _ => scope);
if (plan.Inventory[0].Status != MigrationStatus.Convertible ||
    preview.AcceptedCount != 1 || preview.RejectedCount != 1 ||
    preview.Rows[1].Issue?.ConversionError != ConversionError.Inexact)
    throw new InvalidOperationException("Review the conversion decisions.");

using var data = new MemoryStream();
using var metadata = new MemoryStream();
await preview.WriteAsync(data, metadata, allowPartial: true);
data.Position = metadata.Position = 0;

var limits = new Axiotypic.Observations.ObservationDatasetLimits(
    maxBytes: 65536, maxDepth: 16, maxDefinitions: 1,
    maxCategories: 0, maxBatches: 1, maxRows: 1);
var restored = await ObservationExchange.ImportDatasetAsync(
    manifest, metadata, 8192, 8, data, limits, (batch, row) => scope);
if (restored.ImportedCount != 1 || restored.Rows[0].Local is not Observation<Amount> copy ||
    copy.Id != first.Id || copy.Time != first.Time || copy.Recorded != first.Recorded ||
    copy.MeasureId != minutes.Id || copy.Value.GetAmount() != 1.5m)
    throw new InvalidOperationException("The migrated answer failed verification.");
```

The 90-second answer becomes 1.5 minutes. One second has no exact decimal representation
in minutes. The second row remains in the preview with its issue and original value.
Keeping seconds as the destination unit would let both values through if the bounds
also admit them.

### Cutover and rollback

The dry run compares the original records before any unit conversion or batching.
If two trusted rows reuse an ID for different answers or cases, all their copies
receive `RecordConflict`. A partial export omits the entire conflicting group.
Resolve it against the original source and rerun the preview. Identical copies
retain their individual archive positions.

1. Supply the independent scope for each original zero-based index to `DryRun`. Return
   null when unknown. The constant scope above works only for a single known case and
   source. The plan neither assigns IDs nor consults a clock.
2. Reconcile `AcceptedCount + RejectedCount` with the archive size and review `IssueCounts`.
   Keep `SourceCatalogRevision`, the crosswalk, the manifest and every preview row.
   Each `SourceIndex` links an `Original` to its `Candidate` and output `BatchIndex` and
   `RowIndex`, or to an `Issue`. Accepted rows retain their order. A change of registration
   starts a new batch. A rejection consumes no output position.
3. Write the dataset and the manifest to **separate new, empty streams**. For files use
   `FileMode.CreateNew` alongside the archive. The caller owns both streams. The two
   writes are independent. If either fails, discard the incomplete pair and retry with
   new destinations. The default writer refuses any rejected rows.
4. Reopen both files with the intended reader and trusted catalog. Set limits for the
   manifest and dataset separately. Dataset row and category limits apply across the
   whole document. Compare every restored ID, time, target, case, source and value with
   the approved preview. Account for any authorized exclusions separately.
5. Switch readers only after both files and the position report agree. Retain the
   original archive and its reader so that reverting the switch restores the previous
   interpretation. The library provides in-process APIs. The application owns file
   publication, database transactions, audit storage and rollback.

## Release checks

Use the SDK in [global.json](../global.json). From the repository root run the solution
checks and the Release build of the family.

```shell
dotnet format Indelvi.slnx --verify-no-changes
dotnet build Indelvi.slnx
dotnet test --solution Indelvi.slnx
dotnet build observations/observations.slnf -c Release
dotnet test --solution observations/observations.slnf -c Release --no-build
```

### Validate the packages

Use a checkout with full history, fetch the family tags and use PowerShell 7.2 or later.
The scripts use the SDK selected by the repository. The package job in CI runs both
scripts on Linux with read-only permissions.

```powershell
git fetch origin --tags
./observations/eng/Test-PackageChecks.ps1
./observations/eng/Validate-Packages.ps1 -CheckOnly
```

The first script tests the release rules. The [validator](../observations/eng/Validate-Packages.ps1)
rebuilds the baseline packages from their release sources in a separate directory.
.NET package validation compares each current public API with its own baseline. It fails on a
breaking change unless the project's `CompatibilitySuppressions.xml` accepts it. Review each new
entry, add the change to the release notes, and regenerate the file by packing with
`-p:ApiCompatGenerateSuppressionFile=true` and the validator's baseline options.

| Package | Baseline | Source |
| --- | --- | --- |
| Abstractions | `0.1.0` | `observations/v0.1.0` |
| Observations | `0.2.0-preview.1` | `observations/v0.2.0-preview.1` |
| Exchange | None | First release |
| Numerics | `0.2.0-preview.1` | `observations/v0.2.0-preview.1` |
| EntityFrameworkCore | `0.2.0` | Commit `9d0d88c` from the published package manifest |

The EF Core release has no family tag. Its [version pin](../observations/test/PackageConsumers/Directory.Packages.props)
records the full source commit. The validator also checks each current package's
dependencies, target framework, assembly, XML documentation, license, README,
symbols and repository commit.

The [consumer projects](../observations/test/PackageConsumers) first run against the
current packages. When any version still matches its baseline, they run again with
the rebuilt release packages for those unchanged versions. This tests the original
dependency declarations alongside any new packages. Each run has its own feed and
fresh cache. Only that feed can supply `Indelvi.*`. The validator compares the restored
package files with the selected builds before running the consumers.

| Consumer | What it exercises |
| --- | --- |
| Recording | Fully trimmed C# executable with reflection-based JSON disabled, a legacy zero and a recorded answer, without the Axiotypic measurement and observation packages, Numerics, F# or EF Core |
| Exchange | Fully trimmed C# executable with reflection-based JSON disabled, exact conversion and exchange of a legacy zero, without Numerics, F# or EF Core |
| Analysis | F# measured input and mean, cohort selection and retransmission handling through the Numerics package |
| Persistence | EF Core converters with in-memory SQLite, without the recording or Numerics packages |

For a disconnected rehearsal, run `./observations/eng/Validate-Packages.ps1 -Offline`.
The local NuGet cache must already contain the third-party dependencies of every
baseline and the current build, including the runtime and trimming tools. Use the
normal authenticated run to verify feed access.

### Select release candidates

No release candidates are currently selected. Validation still checks all five
packages and runs the consumers. It creates no staging directory in this state.

For the next release, update the [family versions](../observations/Directory.Build.props)
and [consumer pins](../observations/test/PackageConsumers/Directory.Packages.props)
together. Keep `BaselineVersion` at each package's most recent published version.
For an untagged release, set `BaselineCommit` to the full commit recorded in its
published manifest. Set `ReleaseCandidate="true"` only on the packages to publish.

List dependencies before their consumers in the pins. Supply `PackageReleaseNotes`
in each selected project and keep its description and search tags current. The validator
checks the dependency order in the packed manifests and groups candidates by version.

CI uses `-CheckOnly` to validate packages without staging a release. To rehearse a
selected release locally, pass its exact new version to `-ReleaseVersion` instead.
The validator rejects a version with no selected packages.

Candidates must advance past their baseline. By default an existing family tag blocks
staging. An explicit `-ReleaseVersion` accepts the matching tag only when it points to
the checked-out commit. Supply known additional identities as `PackageId/Version` strings
to `-Published` to reject those versions locally. The validator never contacts a publishing
endpoint.

A successful staging run prints a `candidates` directory under `artifacts/observations`
with the selected packages, symbols, release notes and SHA-256 checksums. When staging
multiple versions locally, each directory has a version suffix. Other directories contain
validation inputs, including rebuilt packages with previously released versions.

Before a release, also run the guide examples and the
[F# unit mismatch check](measurement-fsharp.md#check-the-unit-boundary). The solution tests
pin compact JSON, the default binding manifest, derived identifiers and repeatable hashes.
Applications can store all four, so a release must not change them.

### Publish to GitHub Packages

Run [Publish Observations](../.github/workflows/publish-observations.yml) manually
from `main` in the source repository. The workflow uses the repository owner's GitHub
Packages registry. Only the publication job can write packages. It uses the job token.
Each run publishes the selected packages of one version. Release a changed Abstractions
version before the packages that depend on it.

1. Review and merge the release changes. In Actions, enter the exact new version
   and leave **Publish** off. Check the Linux solution and Windows family tests,
   the release notes in the job summary and the downloadable artifact. The dry run
   checks registry access, existing versions and required Indelvi dependencies outside
   the selection.
2. Create and push the family tag `observations/v<version>` on that reviewed
   commit. Confirm that `main` still points to it. Dispatch the workflow again with
   the same version and **Publish** enabled. A tag push alone does nothing. The workflow
   checks the tag and source commit before publishing.
3. The publishing run repeats validation and saves its own artifact. The writer
   downloads that artifact by ID, checks its files against the validation job's
   checksum digest and rechecks all registry prerequisites before the first upload.
   It pushes dependencies first. Symbols stay in the workflow artifact.
4. Confirm that the read-only verification job passes. It restores the selected
   packages from GitHub Packages into a fresh cache, checks their bytes against the
   artifact and runs the relevant consumers listed above. An Abstractions release runs
   the persistence consumer.

If a push or verification fails, rerun the failed jobs to reuse the validated artifact.
An existing version is skipped only when the downloaded package matches byte for byte.
If the contents differ, stop and investigate. Allocate a new version for a changed
package. Never move a release tag or replace a published package.

After successful publication, remove the released packages' `ReleaseCandidate`
attributes and update their baselines to the published versions. Delete their
`CompatibilitySuppressions.xml`, because the new baseline includes those changes. Remove any previous
`BaselineCommit` override when a new family tag supplies the baseline. Update the
published versions in this guide and in the [package README](../observations/README.md#published-packages).

FHIR and xAPI mappings, archive-specific scope resolution and any policy for rounding
inexact quantities remain outside the implemented exchange profile.

# Adopting and migrating Indelvi observations

The recording, exchange, migration and analysis APIs are implemented. This guide covers
the order in which to adopt them and the checks to make before switching an archive.
See the [API guide](observations.md) for the data model and [F# examples](measurement-fsharp.md)
for measured inputs and reductions.

## Package decisions

These .NET 11 packages share one version and are released together to Indelvi's
public feed. See [versioning and releases](versioning.md) for the feed, the versioning
policy and the earlier versions on GitHub Packages. Map `Indelvi.*` and `Axiotypic.*`
to their owners' public feeds, as the [NuGet example](versioning.md#use-the-feed) shows.

When upgrading from 0.8.0, update any direct Axiotypic references to `0.28.0` and rebuild callers. Stored
values and JSON do not change.

When upgrading from 0.7.0, update any direct Axiotypic references to `0.27.0` and rebuild callers. Use
`IsInitialized` to detect missing values. The character span formatting overloads now agree on the
diagnostic text `<uninitialized>`.

When upgrading from 0.6.0, update any direct Axiotypic references to `0.26.0`. Rebuild callers and any
libraries that generate JSON metadata before resuming writes. Follow the migration steps for
[Observations](../observations/README.md#upgrade-from-060),
[Elements](../elements/README.md#upgrade-from-060) and [Speech](../speech/README.md#upgrade-from-060).

| Indelvi package | Use it for |
| --- | --- |
| `Indelvi.Observations.Abstractions` | Interfaces, local values and identifiers |
| `Indelvi.Observations` | Measures, recording and compact JSON |
| `Indelvi.Observations.Exchange` | Bindings, recording of measured quantities, exchange and migration |
| `Indelvi.Observations.Numerics` | Optional selection, projections, alignment and protocol summaries |
| `Indelvi.Observations.EntityFrameworkCore` | Optional persistence converters over the abstractions and EF Core 11.0.1 |

Each release declares the [central versions](../Directory.Packages.props) at its tag.
Like Indelvi, Axiotypic releases every package at one version, and mixing its versions
is not supported. Every package declares Axiotypic `0.19.0` from `0.3.0-preview.1` to
`0.3.0-preview.3`, `0.21.0` in `0.3.0-preview.4`, `0.22.0` in `0.3.0-preview.5`, `0.23.0` in
`0.3.0` and `0.4.0`, `0.24.0` in `0.5.0`, `0.25.0` in `0.6.0`, `0.26.0` in `0.7.0`, `0.27.0` in `0.8.0`,
and `0.28.0` in `0.9.0`.
On GitHub Packages, Abstractions `0.1.0` and EF Core `0.2.0` declare `Axiotypic.Values`
and `Axiotypic.Values.Primitives` `0.2.0`, and the `0.2.0-preview.1` previews declare `0.3.0`.

* `Axiotypic.Values` owns units, decimal quantities and exact conversion.
* `Axiotypic.Measurements` and `Axiotypic.Observations` own variable definitions,
  domains, categories, context, missing responses, batches, datasets and portable JSON.
  Only the exchange and analysis packages depend on them. In `0.2.0-preview.1`, the
  recording package holds the exchange and migration types.
* The analysis adapter uses `Axiotypic.Measurements.Numerics` and `Axiotypic.DataFrames`.
  Recording and migration do not require the adapter.
* F# callers can add `Axiotypic.Values.FSharp` and, for measured reductions,
  `Axiotypic.Statistics.FSharp`. The F# tests use `FSharp.Core` `11.0.102`.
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
checks in both configurations.

```shell
dotnet format Indelvi.slnx --verify-no-changes
dotnet build Indelvi.slnx
dotnet test --solution Indelvi.slnx
dotnet build Indelvi.slnx -c Release
dotnet test --solution Indelvi.slnx -c Release --no-build
```

### Validate the packages

Use a checkout with full history, fetch the release tags and use PowerShell 7.2 or later.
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
entry, describe the change in the GitHub release, and regenerate the file by packing with
`-p:ApiCompatGenerateSuppressionFile=true` and the validator's baseline options.

Each package's baseline is the previous release, built from its `v<version>` tag. The
[pins](../observations/test/PackageConsumers/Directory.Packages.props)
name it as `BaselineVersion`. After each release, a follow-up pull request moves every
baseline to the new version, as [versioning and releases](versioning.md#publish-a-release)
describes. The validator checks the version, dependencies, target framework and repository
commit. It requires the manifest, assembly, XML documentation, license, README and any
required notices. It rejects extra files in both the package and its symbol archive.

Before it builds anything, the validator reads the last release from the `v<version>` tags,
up to the repository version. It fails when a baseline is not that release, or when a package
has no baseline although the pins in the release's tag include it. A package that no release
includes yet has no baseline, and the validator prints a line to say that it is not compared.
It ignores a tag whose version `FailedReleases` lists, because that release
[failed before it pushed a package](versioning.md#recover-from-a-failed-release).

Between a release and its follow-up pull request, the new tag exists but no pin names it.
CI also checks `main` and other pull requests in that time, so the validator prints a warning
instead of failing, and holds the pins to the release before. The warning becomes a failure
when the next release pull request changes the version, or when some pins name the new
release and others do not.

The [consumer projects](../observations/test/PackageConsumers) run against the current
packages, with their own feed and a fresh cache. Only that feed can supply `Indelvi.*`.
The validator compares the restored package files with the packages it built before
running the consumers.

| Consumer | What it exercises |
| --- | --- |
| Recording | Fully trimmed C# executable with reflection-based JSON disabled, a stored measure, a legacy zero and a recorded answer, without the Axiotypic measurement and observation packages, Numerics, F# or EF Core |
| Exchange | Fully trimmed C# executable with reflection-based JSON disabled, exact conversion and exchange of a legacy zero, without Numerics, F# or EF Core |
| Analysis | F# measured input and mean, cohort selection and retransmission handling through the Numerics package |
| Persistence | EF Core converters for observations and speech with in-memory SQLite, without the recording or Numerics packages |
| Speech | Fully trimmed C# executable with reflection-based JSON disabled, transcriptions and stored sounds, without the recording package or EF Core |
| Elements | Fully trimmed C# executable with reflection-based JSON disabled, a derived word identifier and observations of a sound, word, sentence and checklist item, without Numerics or EF Core |

The Elements consumer also generates metadata for a stored word measure and for words and labels
used as JSON values and dictionary keys. It checks that valid inputs round-trip, that the measure
keeps its original identifier and that writing an uninitialized value or key fails.

For a disconnected check, run `./observations/eng/Validate-Packages.ps1 -CheckOnly -Offline`.
The local NuGet cache must already contain the third-party dependencies of every
baseline and the current build, including the runtime and trimming tools. Run without
`-Offline` to verify feed access.

### Release the packages

Every package has the [repository version](../eng/Version.props), so validation treats
them all as release candidates until that version has a release tag. Each candidate
must advance past its baseline and link to the release's GitHub page. The validator checks the
dependency order of the pins against the packed manifests. To rehearse a release, pass
the repository version to `-ReleaseVersion`. Supply known additional identities as
`PackageId/Version` strings to `-Published` to reject those versions locally. The
validator never contacts a publishing endpoint.

CI runs the C# programs in this guide and the [API guide](observations.md), runs the
[F# examples](measurement-fsharp.md) and checks that the compiler rejects a
[unit mismatch](measurement-fsharp.md#check-the-unit-boundary). To run them yourself, use
[`Test-GuideExamples.ps1`](../observations/eng/Test-GuideExamples.ps1). The solution tests
pin compact JSON, the default binding manifest, derived identifiers and repeatable hashes.
Applications can store all four, so changing one is a breaking change. Its release notes
must say how to migrate stored values. Version `0.3.0-preview.1` changes the repeatable
hash of every observation and `GroundPoint`, because Axiotypic `0.19.0` combines hash codes
in order. The hash of a single value or identifier did not change.

To choose the version, publish to the feed and update the baselines afterward, follow
[versioning and releases](versioning.md).

FHIR and xAPI mappings, archive-specific scope resolution and any policy for rounding
inexact quantities remain outside the implemented exchange profile.

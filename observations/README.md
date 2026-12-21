# Observations

A measure defines what to record. An observation pairs the measure's identifier with a value and
the time it was observed. The time it was recorded can be later.

## Published packages

All four packages target .NET 11 and are available from GitHub Packages. Restoring them
requires read access to the Indelvi packages and their Axiotypic dependencies. The model
and its abstractions use the `Indelvi.Observations` namespace.

| Package | Published version | When to use it |
| --- | --- | --- |
| `Indelvi.Observations.Abstractions` | `0.1.0` | Define a value or parameter, or work with the `IMeasure` and `IObservation` interfaces. |
| `Indelvi.Observations` | `0.2.0-preview.1` | Create measures, record observations and exchange or migrate batches. Depends on the abstractions. |
| `Indelvi.Observations.Numerics` | `0.2.0-preview.1` | Select cohorts, align attempts, project values and check coverage before summarising results. Depends on the recording package. |
| `Indelvi.Observations.EntityFrameworkCore` | `0.2.0` | Map identifiers, counts, amounts, binary choices and ratings to database columns. Uses the stable abstractions and EF Core. |

Choose the EF Core adapter alone for persistence without the recording and analysis previews.

## Record a count

This measure counts completed laps. Its URI identifies the measure across observations.
An absolute count uses whole numbers and needs no separate unit.

```csharp
using System;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Observations;

var laps = new Measure<Count>(
    new Uri("https://example.org/measures/completed-laps"),
    MeasurementLevel.Absolute,
    "Completed laps",
    "The participant completed this many laps.");

Observation observation = Observation.Create(laps, new Count(3u));
var options = ObservationShapeRegistry.Default.CreateJsonOptions(new DefaultJsonTypeInfoResolver());
var json = JsonSerializer.Serialize(observation, options);
var restored = JsonSerializer.Deserialize<Observation>(json, options);

if (restored is Observation<Count> count)
{
    Console.WriteLine(count.Value);
}
```

Serialising through the base type includes the numeric discriminator. Its JSON property is
`d` for an observation and `type` for a measure. Observations store times in UTC and write
them as Unix milliseconds. Both `Observation` and `IObservation` include the recording time
(`r`) for historical observations.

Every compact answer requires `v`. A parameterised answer also requires `p`. An explicit
zero, false or Never remains a present answer. Reuse the options from `CreateJsonOptions`
when reading archives. They reject duplicate properties and allow omitted recording times
and default measure sequence numbers. With your own options, set `AllowDuplicateProperties`
to `false` to prevent a later value from overwriting an earlier one.

An observation needs a valid measure identifier and a time on or after 1 January 2000 UTC.
Use a named rating for `Completeness` and `SpeechClarity`. Their default value is invalid.
If you define a value type whose default cannot be recorded, implement
`IObservationValue.IsDefaultValid` to return `false`.

## Add a parameter

`ObservationShapeRegistry.Default` provides six value types without parameters. These are
`Binary`, `BehaviorFrequency`, `Count`, `Amount`, `SpeechClarity` and `Completeness`.

To distinguish individual items within a measure, implement `IObservationParameter` and use
`ObservationShape.Create<TValue, TParam>` with a distinct measure type. Add the shape with
`WithShapes`. Call `CreateJsonOptions` on the resulting registry with your resolver.
If you generate JSON metadata at build time, include both derived types in the context,
pass that context to `CreateJsonOptions` and serialise through the returned options.

`ObservationComparer.Measurement` orders parameters of the same type by their integer or
ordinal text identifiers. If distinct parameters can share an identifier, supply your own
comparer for sorted collections.

## Bind a measure and exchange an answer

Use a catalogue to associate a local URI with an exact definition revision, a procedure and
a registered JSON shape. The stored unit comes from the measure. Pass a quantity in its
original unit and the recording API converts it exactly before checking the bounds.

```csharp
using System;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Indelvi.Observations;

var practice = new Measure<Amount>(new Uri("https://example.org/measures/practice-v1"),
    MeasurementLevel.Ratio, "Practice", "Time spent practising.",
    unit: "min", isExtensive: true);
var binding = MeasureBinding.Duration(practice, new DefinitionId("practice.duration", 1),
    procedureKey: "independent-v1", maximum: 240m);
var catalogue = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding);
var handle = catalogue.Resolve<Amount, decimal>(practice.Id);
var input = new DecimalQuantity(90m, KnownUnits.Second);
var local = AssessmentRecording.RecordQuantity(handle, input, TimeProvider.System);

var scope = new ExchangeScope("child-7", "timer-1");
var shared = ObservationExchange.Export(handle, local, scope);
var imported = ObservationExchange.Import(handle, shared, scope);
Console.WriteLine(imported.Local.Value.GetAmount()); // 1.5 minutes
```

`TryRecordQuantity` reports the underlying conversion error or domain issue. One second in
minutes is inexact. Use a finer storage unit or record a separately documented rounding
decision. An unbound measure still works with the original local factories and JSON.

For ratings use `MeasureBinding.SpeechClarity`, `Completeness`, `BehaviorFrequency` or
`Binary`. Use `AbsoluteCount` for counts with implicit unit one. A parameterised rating
requires its closed shape and a reversible `TargetCodec.Integer` or `TargetCodec.Text`.
For example, `word-v1:17` identifies a word in a vocabulary. The case identifies the child.

Supply the expected scope on import from a trusted case mapping. `TryImport` rejects a
different scope, revision, procedure or target scheme. A missing result, an interval or a
timestamp with sub-millisecond precision cannot become a compact answer. Keep the shared
row on failure. Use `ObservationExchange.Export(handle, imported)` on a successful import
to retain the original offsets and result availability.

## Measured input in F#

Reference `Axiotypic.Values.FSharp` in the F# caller. The same .NET catalogue and recording
methods accept quantities from its unit bindings. The following function requires seconds.

```fsharp
open System
open Microsoft.FSharp.Data.UnitSystems.SI.UnitSymbols
open Axiotypic.Values.FSharp
open Indelvi.Observations

let recordTimer (handle: RegisteredMeasure<Amount, decimal>) (elapsed: decimal<s>) =
    let input = UnitBindings.ofDecimal UnitBindings.seconds elapsed
    AssessmentRecording.RecordQuantity(handle, input, TimeProvider.System)
```

Use `recordTimer handle 90M<s>` for the duration above. F# checks the source unit at compile
time. The registration connects that quantity to the unit used by the local `Amount`.

## Exchange a batch or dataset

A batch groups attempts for one variable. Keep the expected case and source for each
position in an independent list. Continuing the duration example with a single case,

```csharp
var batch = ObservationExchange.ExportBatch(handle, [local], _ => scope);
using var wire = new System.IO.MemoryStream();
Axiotypic.Observations.ObservationJson.WriteBatch(wire, batch);
wire.Position = 0;
var copy = Axiotypic.Observations.ObservationJson.ReadBatch<decimal>(
    wire, catalogue.Variables, new Axiotypic.Observations.ObservationJsonLimits(65536, 16, 1));
var report = ObservationExchange.ImportBatch(handle, copy, _ => scope);
foreach (var row in report.Rows)
{
    if (row.Imported is { } pair) Console.WriteLine(pair.Local.Value.GetAmount());
    else Console.WriteLine($"Row {row.RowIndex} was rejected ({row.Issue!.Code}).");
}
```

Each position has an imported pair or an issue. Return `null` from the callback for an
unknown scope. The report keeps the original batch in `Source`, including repeated targets
and missing responses. Use `IssueCounts` to report exclusions without logging identifiers.

Give each attempt a unique observation ID within its source. Identical retransmissions
keep their original positions. If the same source and record key identify different
answers, `ExportBatch` throws. Batch and dataset imports report `RecordConflict` for
every conflicting copy with a verified scope, including copies in different batches
of the dataset. Keep the source records for investigation.

For multiple definitions, use `Axiotypic.Observations.ObservationDataset.Create` with
`catalogue.Variables` and the batches, then `ObservationJson.WriteDataset`. Write a separate
`BindingManifest` for readers that need compact Indelvi answers. Build the trusted manifest
from the application's registrations, source key and immutable catalogue revision. Its
format 1 records each URI, local ID, discriminator, shared definition revision, procedure
and any target scheme and codec revision. The procedure key refers to the protocol.
Existing bindings keep the descriptive rule. A binding that declares a total also records
its aggregation rule and protocol key. Retain the local catalogue for statements, names
and sequence. Change the mapping revision when changing the rule, protocol or codec.
The default rule preserves the existing manifest bytes. Upgrade readers before enabling
an aggregation protocol. Readers that only know the descriptive rule reject the new mapping.

```csharp
var manifest = BindingManifest.Create(catalogue, scope.SourceKey, catalogueRevision: 2);
var dataset = Axiotypic.Observations.ObservationDataset.Create(catalogue.Variables, batch);
using var metadata = new System.IO.MemoryStream();
using var data = new System.IO.MemoryStream();
manifest.Write(metadata);
Axiotypic.Observations.ObservationJson.WriteDataset(data, dataset);
metadata.Position = data.Position = 0;
var limits = new Axiotypic.Observations.ObservationDatasetLimits(
    maxBytes: 65536, maxDepth: 16, maxDefinitions: 1, maxCategories: 0, maxBatches: 1, maxRows: 1);
var results = ObservationExchange.ImportDataset(
    manifest, metadata, 8192, 8, data, limits, (batchIndex, rowIndex) => scope);
```

Use the stream overload for incoming files. It verifies the manifest, reads bounded
format 1 JSON and checks every supplied definition before consulting the scope callback.
Categories and rows count across the whole dataset. Malformed files raise a JSON exception
with wire diagnostics. An incompatible catalogue fails the import. Neither file can load
a codec. The application supplies the registrations and decides whether to persist any rows.

A single batch can mix procedures and targets. A row must select exactly one binding by
definition, procedure and target scheme. Ambiguous or unrepresentable rows retain their
zero-based batch and row indices and an issue. Refer back to `results.Source` for the
original shared context, including any offset and result time.

## Preview an archive migration

Inventory the archived measure declarations separately for each source and catalogue
revision. Pass all declarations, including duplicates, so conflicting uses of an ID are
visible. Use the source records to establish which protocol and units applied. A number
alone cannot distinguish seconds from minutes.

```csharp
var seconds = new Measure<Amount>(new Uri("https://example.org/measures/practice-seconds"),
    MeasurementLevel.Ratio, "Practice", "Time spent practising.", unit: "s", isExtensive: true);
var mappings = new System.Collections.Generic.Dictionary<MeasureId, MeasureId>
{
    [seconds.Id] = practice.Id
};
var plan = ObservationMigration.Inspect(manifest, 1, [seconds], mappings);
var original = seconds.CreateObservation(new Amount(90m));
var preview = plan.DryRun([original], _ => scope);
Console.WriteLine($"{preview.AcceptedCount} accepted, {preview.RejectedCount} rejected");
```

Review `plan.Inventory` and `plan.StatusCounts` before processing rows. Compatible measures
keep their IDs. A duration conversion needs an explicit mapping to a new URI and known
units. An unknown unit is unresolved. Conflicting historical declarations block the entire
identifier. Every converted value must be exact and within the destination bounds.
For example, 90 seconds becomes 1.5 minutes, while one second fails exact conversion.

The dry run retains each original position, proposed compact answer or issue, and output
batch and row indices. It preserves observation IDs and timestamps. Use
`preview.Write(newDataset, newManifest)` with two new, empty streams. Use
`FileMode.CreateNew` for files. Rejections block both writes unless you explicitly pass
`allowPartial: true`. Keep the originals, source revision, mapping and position report.
The two writes are independent. Reopen both outputs in a fresh process and verify the
scope, identifiers, times, converted values and exclusions before switching readers.

In F#, the same API accepts measured inputs and curried scope functions. For example,
with `recordTimer`, `handle` and `scope` as above,

```fsharp
let answer = recordTimer handle 90M<s>
let batch = ObservationExchange.ExportBatch(handle, [| answer |], fun _ -> scope)
let report = ObservationExchange.ImportBatch(handle, batch, fun _ -> scope)

let previewArchive (plan: MigrationPlan) (archive: Observation array) =
    plan.DryRun(archive, fun _ -> scope)
```

## Analyse an assessment cohort

Reference `Indelvi.Observations.Numerics` in the analysis project. The recording packages
remain independent of Numerics and F#. Using the duration handle and batch above, select
the expected case, procedure and source before applying a missingness policy.

```csharp
var selection = new Indelvi.Observations.Numerics.AssessmentSelection(
    handle.ProcedureKey, [scope.CaseKey], context => context.SourceKey == scope.SourceKey);
var cohort = Indelvi.Observations.Numerics.AssessmentCohort.Select(handle, batch, selection);
var projection = cohort.Project("practice", Axiotypic.Measurements.Numerics.MissingPolicy.Omit);
foreach (var row in projection.Report.Rows)
{
    if (row.OutputIndex is int i)
        Console.WriteLine($"Source row {row.SourceIndex} supplied {projection.Column.Values[i]} minutes.");
}
```

For a targeted handle supply one canonical `targetKey`, such as `"word-v1:17"`. Include
`populationKey` if the definition declares one. The predicate receives matching contexts.
Distinct attempts stay separate. Identical retransmissions with a source and record key
contribute once. Resolve conflicting copies before selection.

| Policy | Effect on eligible missing answers |
| --- | --- |
| `Omit` | Keep the original reason in the report and omit the value. |
| `Reject` | Throw `ProjectionException` with the source index. |
| `Preserve` | Keep a placeholder and a separate `Column.Present` bit when the placeholder is valid. |

Check validity before reducing a preserved column. A frequency of Never is a valid zero.
A missing clarity rating cannot use zero, so use `Omit` or `Reject` for that question.
Import `Axiotypic.Measurements.Numerics` for `Column.CategoryCounts()` and
`Column.TryQuantile(0.5, out var median)`. Unclear and Clear give category counts
`[1, 0, 1]` and a lower median of Unclear.

Decimal projections keep the storage unit and exact values. With the adapter namespace
in scope, `cohort.ProjectDouble("practice", policy)` returns an approximate column plus
its `Exact` companion. Distinct decimals can become equal doubles. Keep the report,
source definitions and original batches alongside a saved Numerics frame.

### Align attempts and check coverage

Use `AssessmentAlignment.Create(left, right, mapping)` for two cohorts. An `AttemptMap`
names both procedures and supplies a function for each side mapping source and record
keys to a shared attempt identifier. Use a trusted roster to establish that identifier.
The join also compares case and target. Ambiguous attempts fail. In `alignment.Rows`,
a null index means no matching record, while a missing reason describes an existing
record. `alignment.Project("left", "right", policy)` projects matched pairs together.
Under `Omit` it retains complete pairs only. Each frame source index addresses
`alignment.Rows`, which holds both original positions.

Bindings default to descriptive summaries. To permit totals, apply a rule **before**
building the catalogue. For example, the following protocol covers one 90-second
session. In an application, look up the session window independently for each source
and record. The expected window applies to each selected case.

```csharp
var sessions = binding.WithAggregation(AggregationRule.DisjointDurations("session-v1"));
var registered = MeasureCatalogue.Create(ObservationShapeRegistry.Default, sessions)
    .Resolve<Amount, decimal>(practice.Id);
var timed = Indelvi.Observations.Numerics.AssessmentCohort.Select(registered, batch, selection);
var window = Axiotypic.Observations.EffectiveTime.During(local.Time, local.Time.AddSeconds(90));
var coverage = new Indelvi.Observations.Numerics.DurationCoverage("session-v1", window,
    (source, record) => source == scope.SourceKey && record == shared.Context.RecordKey ? window : null);
var summary = Indelvi.Observations.Numerics.AssessmentSummary.TotalDuration(timed, coverage);
Console.WriteLine($"{summary.Total.Amount} minutes ({summary.Coverage})");
```

A duration total requires an extensive ratio measure and disjoint intervals per case.
Adjacent sessions are allowed. Unknown or overlapping coverage fails. Gaps, missing
answers and absent cases yield a partial result. Use `AssessmentSummary.Rate` with a
positive duration exposure. Use `DistinctTargets` to union qualifying target keys
across sessions before counting distinct words.

For successes and opportunities, bind distinct extensive absolute counts with the same
`AggregationRule.DisjointTrials(protocolKey)`. Supply `TrialCoverage` with the expected
case, target and trial group keys and an `AttemptMap`. `AssessmentSummary.PoolTrials`
checks each pair and retains the counts. For 1/2 and 9/10, `PooledFraction` is 10/12,
while `MeanSessionFraction` is 70%. An empty session has no fraction. Zero successes in
five trials gives zero. An absent group makes coverage partial. The caller supplies
the evidence that trial groups are disjoint. Revalidate any derived result against its
destination measure before recording it.

### Measured reductions in F#

Add `Axiotypic.Numerics.FSharp` and `Axiotypic.Values.FSharp` in the F# consumer. The
following function computes the mean of the selected **attempts** with present answers.
For equal weighting per child, first select one attempt per child under the protocol.

```fsharp
open Axiotypic.Measurements.Numerics
open Axiotypic.Numerics.FSharp
open Axiotypic.Values.FSharp
open Axiotypic.Values.Units
open Indelvi.Observations.Numerics

let meanMinutes (cohort: AssessmentCohort<decimal>) =
    let column = cohort.Project("practice", MissingPolicy.Omit).Column
    let storage = nonNull column.SourceDefinition.StorageUnit
    let samples: decimal<minute> array =
        column.Values
        |> Seq.map (fun x -> UnitBindings.inExact UnitBindings.minutes (DecimalQuantity(x, storage)))
        |> Seq.toArray
    if samples.Length = 0 then None else Some (Measured.meanDecimal samples)
```

## Store values with Entity Framework Core

Install `Indelvi.Observations.EntityFrameworkCore` only in projects that use EF Core.
Add `using Indelvi.Observations.EntityFrameworkCore;` and configure each property in
`OnModelCreating`. For example, for a `Reading` entity with four typed properties:

```csharp
var reading = modelBuilder.Entity<Reading>();
reading.Property(r => r.Id).HasConversion(ObservationIdToInt64Converter.Default);
reading.Property(r => r.Measure).HasConversion(MeasureIdToInt64Converter.Default);
reading.Property(r => r.Samples).HasConversion(CountToInt64Converter.Default);
reading.Property(r => r.Distance).HasConversion(AmountToDecimalConverter.Default);
```

The first three converters store signed 64-bit integers. The amount converter passes the
`decimal` value to the database provider without rounding it. Choose a column that can
store both the whole and fractional digits your measurements need.

A `decimal(28, 16)` column allows 12 whole digits and 16 fractional digits. A valid
`Amount` such as `0.00000000000000001` needs 17 fractional digits and can round to zero
in that column. For finer measurements, choose a higher scale and enough precision for
the whole digits, or use another storage format that preserves the value.

The default converters throw `InvalidOperationException` when a stored value falls outside
the model type's range. Counts and amounts can be zero. Both identifiers must be nonzero.

### Binary choices and ratings

| Converter | Provider values |
| --- | --- |
| `BinaryToBooleanConverter` | `false` or `true` |
| `YesNoToBooleanConverter` | `false` for No, `true` for Yes |
| `BehaviorFrequencyToByteConverter` | 0 Never, 10 Emerging, 50 Developing, 90 Achieved |
| `SpeechClarityToByteConverter` | 10 Unclear, 50 Developing, 90 Clear |
| `CompletenessToByteConverter` | 10 Partial, 50 Developing, 90 Complete |

Use each converter's `Default` instance with `HasConversion`. The rating converters reject
unknown codes. Zero means Never only for frequency. An uninitialised `YesNo` has no answer,
so the converter rejects it. Use `YesNo.No` to store No. For missing observations, use a nullable
property and column. EF Core passes nulls through without calling the converter.

### Compiled models

EF Core 11 writes the default identifier as zero when it generates a compiled model.
It converts that zero back to the default identifier when it loads the model.
For compiled models, use `ObservationIdToInt64Converter.WithZeroSentinel` and
`MeasureIdToInt64Converter.WithZeroSentinel` in place of the two `Default` instances above.
These converters also read zero from a row as an uninitialised identifier, so use them
only when the database enforces the valid identifier ranges. All other values pass
through the same validation as the default converters.

EF Core also converts each property's sentinel (the value it treats as unset) when it
generates a model. The default structs for `YesNo`, `SpeechClarity` and `Completeness`
are invalid. For non-nullable properties that the application always writes, set a valid
sentinel before generating the model:

```csharp
assessment.Property(a => a.Answer).HasConversion(YesNoToBooleanConverter.Default)
    .HasSentinel(YesNo.No);
assessment.Property(a => a.Clarity).HasConversion(SpeechClarityToByteConverter.Default)
    .HasSentinel(SpeechClarity.Unclear);
assessment.Property(a => a.Progress).HasConversion(CompletenessToByteConverter.Default)
    .HasSentinel(Completeness.Partial);
```

Use this pattern only when the database does not generate a default for the property.
Otherwise EF Core could omit a real answer that equals the sentinel. A nullable property
can use null as its sentinel.

## Build and test

After configuring access to Axiotypic's Values, Measurements and Observations packages, run these commands from the repository root.

```shell
dotnet build observations/observations.slnf
dotnet test --solution observations/observations.slnf --no-build
```

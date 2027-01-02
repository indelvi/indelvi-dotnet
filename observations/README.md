# Observations

A measure defines what to record. An observation pairs the measure's identifier with a value and
the time it was observed. The time it was recorded can be later.

## Published packages

All five packages target .NET 11. They share one version and are released together to
Indelvi's public feed, `https://f.feedz.io/indelvi/indelvi-dotnet/nuget/index.json`, which
needs no credentials. Their Axiotypic dependencies come from Axiotypic's public feed,
`https://f.feedz.io/axiotypic/axiotypic-dotnet/nuget/index.json`. The abstractions, recording
and exchange packages all use the `Indelvi.Observations` namespace.

| Package | When to use it |
| --- | --- |
| `Indelvi.Observations.Abstractions` | Define a parameter, or work with the values, identifiers and the `IMeasure` and `IObservation` interfaces. |
| `Indelvi.Observations` | Create measures, record observations and read or write them as compact JSON. Depends on the abstractions. |
| `Indelvi.Observations.Exchange` | Bind measures to Axiotypic definitions, record measured quantities, and exchange or migrate batches. Depends on the recording package and on `Axiotypic.Measurements` and `Axiotypic.Observations`. |
| `Indelvi.Observations.Numerics` | Select cohorts, align attempts, project values and check coverage before summarizing results. Depends on the exchange package. |
| `Indelvi.Observations.EntityFrameworkCore` | Map identifiers, counts, amounts, binary choices and ratings to database columns. Uses the abstractions and EF Core. |

Choose the EF Core adapter alone for persistence without the recording and analysis packages.
In `0.2.0-preview.1` on GitHub Packages, the recording package also holds the exchange and
migration types. They keep their namespace in the exchange package.
See [versioning and releases](https://github.com/indelvi/indelvi-dotnet/blob/main/docs/versioning.md)
for the versioning policy and the earlier versions on GitHub Packages.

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

Serialize through `Observation` or `Measure` to include the numeric discriminator. Its JSON
property is `d` for an observation and `type` for a measure, and it must come first when read.
JSON written through `IObservation`, or through `IObservation<TValue>` and `IObservation<TValue, TParam>`,
has no discriminator. Observations store times in UTC and write them as Unix milliseconds. Every
form includes the recording time (`r`) for historical observations.

Every compact answer requires `v`. A parameterized answer also requires `p`. An explicit
zero, false or Never remains a present answer. Reuse the options from `CreateJsonOptions`
when reading archives. They reject duplicate properties and a missing discriminator with a
`JsonException`, and allow omitted recording times and default measure sequence numbers.
With your own options, set `AllowDuplicateProperties` to `false` to prevent a later value from
overwriting an earlier one. Leave `RespectRequiredConstructorParameters` as `false`, because the
compact form leaves out these optional values. `JsonSerializerOptions.Strict` sets it to `true`.

A `GroundPoint` requires both coordinates. Its optional `accuracy` defaults to zero, even with
`JsonSerializerOptions.Strict`. Version `0.3.0-preview.3` and earlier omitted zero coordinates when
the options ignored default values. Add those zeros back before reading affected points.

An observation needs a valid measure identifier and a time on or after 1 January 2000 UTC.
Use a named value for `Completeness` and `SpeechClarity`. Their default is invalid. An
observation also refuses an uninitialized parameter that has no identifier, such as a default
`WordId` from `Indelvi.Elements`, because it could not be written as JSON and read back.

When rebuilding a definition, use `Measure<Count>.FromStoredDefinition(id, uri, level, name, statement, sequence)`
to keep the original identifier. The ordinary constructor derives one from the URI. The parameterized measure
offers the same factory. Both report invalid arguments by name, while the JSON reader reports invalid data with
`JsonException`.

Omit the clock to use `TimeProvider.System`. Pass a non-null `TimeProvider` to use a different clock.
This works the same way on a concrete measure, through `IMeasure`, and with `Observation.Create`
and `Observation.CreateHistorical`. Passing an explicit `null` throws `ArgumentNullException`.

## Parse and inspect values

Use `Count.Parse(text.AsSpan())` or `Count.TryParse("12"u8, out var count)` with the default format provider.
Use `count.TryFormat(destination, out var written)` with a character or UTF-8 byte span. Pass an explicit
provider when the culture is part of the data contract.

For values that reject their default, such as `MeasureId`, `MeasurementLevel` and `SpeechClarity`,
`ToString`, interpolation and all overloads of `TryFormat` and `TryFormatInvariant` display
`<uninitialized>`. Labels preserve their case with the general formats `G` and `g`.
Check `IsInitialized` before storing a value. Writing an uninitialized value as JSON throws
`InvalidOperationException`.

The default of `Count`, `Amount`, `Binary` or
`BehaviorFrequency` is already a valid answer. For identifiers, `TryFromInt64` and `TryFromUInt64`
reject out-of-range input. The instance methods `ToInt64()` and `ToUInt64()` return zero for an
uninitialized identifier so EF Core can use zero as a sentinel.

Unary minus returns `Count.Zero` for zero and throws `OverflowException` for a positive count,
including in generic math.

## Add a parameter

Choose the value constraint according to what the generic code needs to do.

| Operation | Value constraint | Supported values |
| --- | --- | --- |
| Convert a value to a number | `IObservationValue` | Includes `YesNo`, `Proportion` and `SignedRatio` |
| Record without a parameter | `IMeasureValue` | `Binary`, `BehaviorFrequency`, `SpeechClarity`, `Completeness`, `Count` and `Amount` |
| Record with a parameter | `IParameterizedMeasureValue` | `Binary`, `BehaviorFrequency`, `SpeechClarity` and `Completeness` |

For example, a method that takes a `Measure<TValue, TParam>` needs
`where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue` and
`where TParam : struct, IEquatable<TParam>`. Implementing a value interface does not add
a new discriminator to the closed set of measure types. `TValue.IsDefaultValid` tells you whether
the default represents a valid value. For example, zero is a valid `Proportion`, but a measure
cannot record a `Proportion`.

Look up a discriminator with `registry.TryGetShape<Count>(out var shape)` or
`registry.TryGetShape<SpeechClarity, WordId>(out var shape)`. The lookup checks the exact types in
that registry. For example, a `Guid` can qualify a binary answer in memory, but it lacks the
`IObservationParameter` identifier needed to register a shape. A registration describes the compact
JSON shape. Exchange also requires a binding, and repeatable hashing requires support for the parameter type.

To read a parameter's identifier, constrain `TParam` to `struct, IObservationParameter`.
Use `parameter.GetParameterType()` to choose between `parameter.GetIntegerId()` and
`parameter.GetTextId()`. Asking for the wrong kind throws `ParameterTypeMismatchException`.
The same exception occurs when the parameter has no identifier. For example, `default(WordId)`
reports an integer identifier and `SpeechSound.Empty` reports a text identifier, but neither can
provide one.

To distinguish individual items within a measure, implement `IObservationParameter` and use
`ObservationShape.Create<TValue, TParam>` with the measure type that names the value and the
kind of item, such as `MeasureType.SpeechClarityWord`. Ratings and binary answers each have
one for a speech sound, a word, a sentence and a checklist item.
[`Indelvi.Elements.Observations`](https://github.com/indelvi/indelvi-dotnet/blob/main/elements/README.md)
has a ready-made shape for each. `MeasureType` is a closed set, because stored JSON holds its
number. `Create` rejects a number without a name, and a measure type for another value or for
no parameter. Add the shape with `WithShapes`.
Call `CreateJsonOptions` on the resulting registry with your resolver. If you generate
JSON metadata at build time, include both derived types in the context, pass that context
to `CreateJsonOptions` and serialize through the returned options.

## Compare observations

Use ordinary equality for complete observations. To group answers by measure identifier and
parameter across different values and times, use `ObservationEqualityComparer.Measurement`.
For example, `answers.Distinct(ObservationEqualityComparer.Measurement)` keeps one answer for
each measurement. Two answers without parameters match when their measure identifiers match.

Pass the comparer to a set or dictionary so the collection uses the same rules for equality and
hashing. Its hash codes are local to the current process and can collide. For a repeatable hash
of the full observation, including the answer and times, use `GetRepeatableHashCode()`.

`ObservationComparer.Measurement` orders parameters of the same type by their integer or
ordinal text identifiers. If distinct parameters can share an identifier, supply your own
comparer for sorted collections.

## Bind a measure and exchange an answer

Reference `Indelvi.Observations.Exchange` for this section and the three that follow.
Use a catalog to associate a local URI with an exact definition revision, a procedure and
a registered JSON shape. The stored unit comes from the measure. Pass a quantity in its
original unit and the recording API converts it exactly before checking the bounds.

```csharp
using System;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Indelvi.Observations;

var practice = new Measure<Amount>(new Uri("https://example.org/measures/practice-v1"),
    MeasurementLevel.Ratio, "Practice", "Time spent practicing.",
    unit: "min", isExtensive: true);
var binding = MeasureBinding.Duration(practice, new DefinitionId("practice.duration", 1),
    procedureKey: "independent-v1", maximum: 240m);
var catalog = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding);
var handle = catalog.Resolve<Amount, decimal>(practice.Id);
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
`Binary`. Use `AbsoluteCount` for counts with implicit unit one. A parameterized rating or
binary answer requires its closed shape and a reversible `TargetCodec.Integer` or `TargetCodec.Text`.
For example, `word-v1:17` identifies a word in a vocabulary. The case identifies the child.

Supply the expected scope on import from a trusted case mapping. `TryImport` rejects a
different scope, revision, procedure or target scheme. A missing result, an interval or a
timestamp with sub-millisecond precision cannot become a compact answer. Keep the shared
row on failure. Use `ObservationExchange.Export(handle, imported)` on a successful import
to retain the original offsets and result availability.

## Measured input in F#

Reference `Axiotypic.Values.FSharp` in the F# caller. The same .NET catalog and recording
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
The [F# examples](https://github.com/indelvi/indelvi-dotnet/blob/main/docs/measurement-fsharp.md)
also exchange a batch, compute a measured mean and summarize ordered ratings.

## Exchange a batch or dataset

A batch groups attempts for one variable. Keep the expected case and source for each
position in an independent list. This example continues from the duration above, with a single case.

```csharp
var batch = ObservationExchange.ExportBatch(handle, [local], _ => scope);
using var wire = new System.IO.MemoryStream();
Axiotypic.Observations.ObservationJson.WriteBatch(wire, batch);
wire.Position = 0;
var copy = Axiotypic.Observations.ObservationJson.ReadBatch<decimal>(
    wire, catalog.Variables, new Axiotypic.Observations.ObservationJsonLimits(65536, 16, 1));
var report = ObservationExchange.ImportBatch(handle, copy, _ => scope);
foreach (var row in report.Rows)
{
    if (row.IsAccepted)
        Console.WriteLine(row.Imported.Local.Value.GetAmount());
    else
        Console.WriteLine($"Row {row.RowIndex} was rejected ({row.Issue.Code}).");
}
```

Each position has an imported pair or an issue. Return `null` from the callback for an
unknown scope. The report keeps the original batch in `Source`, including repeated targets
and missing responses. Use `IssueCounts` to report exclusions without logging identifiers.

Give each attempt a unique observation ID within its source. If one source and ID identify
different answers, `ExportBatch` throws. An import reports `RecordConflict` for every copy with
a verified scope.

For several definitions, write an `ObservationDataset` and a separate `BindingManifest`.
The manifest tells the reader which local measure, JSON shape, procedure and target scheme
each shared definition stands for.

```csharp
var manifest = BindingManifest.Create(catalog, scope.SourceKey, catalogRevision: 2);
var dataset = Axiotypic.Observations.ObservationDataset.Create(catalog.Variables, batch);
using var metadata = new System.IO.MemoryStream();
using var data = new System.IO.MemoryStream();
await manifest.WriteAsync(metadata);
Axiotypic.Observations.ObservationJson.WriteDataset(data, dataset);
metadata.Position = data.Position = 0;
var limits = new Axiotypic.Observations.ObservationDatasetLimits(
    maxBytes: 65536, maxDepth: 16, maxDefinitions: 1, maxCategories: 0, maxBatches: 1, maxRows: 1);
var results = await ObservationExchange.ImportDatasetAsync(
    manifest, metadata, 8192, 8, data, limits, (batchIndex, rowIndex) => scope);
```

Use `ImportDatasetAsync` for incoming files. It verifies the manifest, bounds the dataset and
checks every supplied definition before it calls the scope callback. A malformed file raises
a JSON exception, and an incompatible catalog fails the import. Neither file can load a
codec. Keep `results.Source`, because it holds the original rows for every reported issue.

The API guide explains [conflicts and row diagnostics](https://github.com/indelvi/indelvi-dotnet/blob/main/docs/observations.md#batch-and-dataset-exchange).
The release guide lists the [manifest fields and when to revise them](https://github.com/indelvi/indelvi-dotnet/blob/main/docs/measurement-plan.md#binding-manifest).

## Preview an archive migration

`ObservationMigration.Inspect` compares archived measure declarations with the current
bindings. Its `DryRun` method then proposes a compact answer or reports an issue for every
archived row, and writes nothing. Changing the unit of a duration needs an explicit mapping
to a new URI, and every converted value must be exact. For example, 90 seconds becomes 1.5
minutes, while one second is rejected.

The [migration guide](https://github.com/indelvi/indelvi-dotnet/blob/main/docs/measurement-plan.md#inventory-the-archive)
has a complete example and the checks to make before switching readers.

## Analyze an assessment cohort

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
`populationKey` if the definition declares one. Distinct attempts stay separate, and identical
retransmissions with a source and record key contribute once. Conflicting copies fail.

`MissingPolicy.Omit` leaves out a missing answer and keeps its reason in the report. `Reject`
throws. `Preserve` keeps a placeholder where one is valid, so check `Column.Present` before
reducing the column.
The API guide covers [missing answers, category counts and approximate columns](https://github.com/indelvi/indelvi-dotnet/blob/main/docs/observations.md#select-attempts-before-handling-missing-answers).

### Total a duration

Bindings default to descriptive summaries. To permit totals, apply a rule **before**
building the catalog. For example, the following protocol covers one 90-second
session. In an application, look up the session window independently for each source
and record. The expected window applies to each selected case.

```csharp
var sessions = binding.WithAggregation(AggregationRule.DisjointDurations("session-v1"));
var registered = MeasureCatalog.Create(ObservationShapeRegistry.Default, sessions)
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
answers and absent cases yield a partial result.

The API guide also covers [attempt alignment and pooled trials](https://github.com/indelvi/indelvi-dotnet/blob/main/docs/observations.md#align-attempts-and-pool-trials)
and [rates and distinct targets](https://github.com/indelvi/indelvi-dotnet/blob/main/docs/observations.md#durations-rates-and-vocabulary).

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
`decimal` value to the database provider without rounding it. It asks for a precision of
28 and a scale of 16, which is `decimal(28,16)` on SQL Server. That column holds the 12
whole digits of the largest `Amount` and 16 fractional digits.

A valid `Amount` such as `0.00000000000000001` needs 17 fractional digits and can round
to zero in that column. For finer measurements, or to keep an existing column, set both the
precision and the scale with `HasPrecision`, or set the type with `HasColumnType`. Allow
enough precision for the whole digits.

Version 0.2.0 of the package left the choice to the provider. SQL Server then used
`decimal(18,2)`, which rounds to two decimal places. When you upgrade, the next migration
changes each amount column that has no precision or type of its own. It also changes one that
sets a precision without a scale, which now takes the scale of 16. Values that were already
rounded stay rounded.

The default converters throw `InvalidOperationException` when a stored value falls outside
the model type's range. Counts and amounts can be zero. An observation identifier is from 1
to 9007199254740991 and a measure identifier is from 100000000001 to 999999999999.

The identifier converters write an uninitialized identifier as zero, because EF Core needs that
for compiled models. The default converters then refuse to read the row. Add a check constraint
for the valid range, so that the database rejects the zero when it is written.

### Binary choices and ratings

| Converter | Provider values |
| --- | --- |
| `BinaryToBooleanConverter` | `false` or `true` |
| `YesNoToBooleanConverter` | `false` for No, `true` for Yes |
| `BehaviorFrequencyToByteConverter` | 0 Never, 10 Emerging, 50 Developing, 90 Achieved |
| `SpeechClarityToByteConverter` | 10 Unclear, 50 Developing, 90 Clear |
| `CompletenessToByteConverter` | 10 Partial, 50 Developing, 90 Complete |

Use each converter's `Default` instance with `HasConversion`. The rating converters reject
unknown codes. Zero means Never only for frequency. An uninitialized `YesNo` has no answer,
so the converter rejects it. Use `YesNo.No` to store No. For missing observations, use a nullable
property and column. EF Core passes nulls through without calling the converter.

### Compiled models

EF Core 11 writes the default identifier as zero when it generates a compiled model.
It converts that zero back to the default identifier when it loads the model.
For compiled models, use `ObservationIdToInt64Converter.WithZeroSentinel` and
`MeasureIdToInt64Converter.WithZeroSentinel` in place of the two `Default` instances above.
These converters also read zero from a row as an uninitialized identifier, so use them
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

## Upgrade from 0.8.0

Upgrade all Indelvi packages together, update any direct Axiotypic references to `0.28.0` and rebuild.

No API of this library changes, and stored values and JSON stay the same. [Axiotypic 0.28.0](https://github.com/axiotypic/axiotypic-dotnet/releases/tag/v0.28.0)
renames some collection types and removes some interfaces, so check any code that uses Axiotypic directly.

## Upgrade from 0.7.0

Upgrade all Indelvi packages together, update any direct Axiotypic references to `0.27.0` and rebuild.

Use `IsInitialized` to detect a missing identifier, label or rating. The two-argument character
overload of `TryFormat` and all overloads of `TryFormatInvariant` now write `<uninitialized>`.
If the buffer is too short, they return `false` and report zero characters written. JSON writes
still reject uninitialized values.

## Upgrade from 0.6.0

Upgrade all Indelvi packages together and update any direct Axiotypic references to `0.26.0`. Rebuild and
redeploy callers, including separately distributed libraries that supply a `JsonSerializerContext`. A
context built with 0.6.0 can throw `MethodAccessException` when reading a measure because the JSON
constructors are no longer public.

Remove explicit registrations of Axiotypic's `JsonUtf8SpanSerializableValueConverter` for `MeasurementLevel`,
`YesNo` and `YesNoUnsure`. Let the types select their own converters. An old context or converter can write
`"<uninitialized>"` for a default `MeasurementLevel`, which the reader cannot restore. Before resuming writes,
check that stored definitions keep their identifiers and that writing an uninitialized label or dictionary
key throws `InvalidOperationException`.

- If you handled `NotImplementedException` from negating a `Count`, handle `OverflowException`
  for positive counts instead. Negating zero now succeeds.
- Update generic callers of measures, observations and `ObservationShape.Create` to use the
  [recording constraints](#add-a-parameter) above. They also apply to `RegisteredMeasure`, catalog
  resolution, `ObservationExchange` and `AssessmentCohort.Select` in the Exchange and Numerics packages.
- Replace either constructor that takes a measure identifier with
  `Measure<TValue>.FromStoredDefinition(id, uri, level, name, statement, sequence)` or the equivalent
  on `Measure<TValue, TParam>`. Stored definitions keep their original identifiers and may omit a legacy unit.
- Replace `ObservationParameterProvider<TParam>.Default.GetIntegerId(parameter)` with
  `parameter.GetIntegerId()`. The other two lookups follow the same pattern.
- Replace `measure.CreateObservation(value, null)` with `measure.CreateObservation(value)`. For a
  nullable clock, pass `clock ?? TimeProvider.System`. Recompile calls on both concrete measure types
  even if you omitted the clock. The compiler supplied `null` for the old optional argument, so an
  existing binary can throw `ArgumentNullException` until rebuilt.
- Replace `observation.GetMeasurementHashCode()` with
  `ObservationEqualityComparer.Measurement.GetHashCode(observation)` from `Indelvi.Observations`.
  Implementations of `IObservation` no longer need a measurement hash method. Remove overrides
  of `GetMeasurementHashCodeCore()` from subclasses of `Observation`. The comparer uses
  `MeasureId` and the parameter's equality and hash code. Repeatable hashes are unchanged.
- `Measure.MaxUnitLength`, `IObservationParameter.MinTextLength` and
  `IObservationParameter.MaxTextLength` are now read-only static properties. Read them at
  runtime so changes to the limits reach callers. Replace constant patterns such as
  `length is > Measure.MaxUnitLength` with `length > Measure.MaxUnitLength`.
  Units still allow up to 64 printable ASCII characters without spaces. Text identifiers
  still require 1 to 16 UTF-16 code units. Integer identifier bounds remain constants.
- If you call `MeasureId.FromUri` or `PredecessorId.FromUri` with a named argument, change
  `urn:` to `uri:` for both the `Uri` and `ReadOnlySpan<char>` overloads. Positional calls
  and derived identifiers are unchanged.

## Upgrade from 0.5.0

Upgrade the Indelvi packages together, update any direct Axiotypic references to `0.25.0` and rebuild callers.
Axiotypic `0.25.0` splits `Axiotypic.Numerics`: series and data frames are now in `Axiotypic.DataFrames`, and statistics
are in `Axiotypic.Statistics`. Its [README](https://github.com/axiotypic/axiotypic-dotnet#packages-with-new-names)
lists the new names. `Indelvi.Observations.Numerics` now depends on `Axiotypic.DataFrames`.

Indelvi's API, stored values, identifiers and repeatable hashes do not change.

## Upgrade from 0.4.0

Upgrade the Indelvi packages together, update any direct Axiotypic references to `0.24.0` and rebuild callers.
Use `TryGetValue` to read an identifier, `SpeechClarity` or `Completeness` when it might be uninitialized.
For example, `default(MeasureId).TryGetValue(out _)` returns `false`.

Converting an observation value or label to its underlying representation now requires a cast or a
named method. Previously, a comparison between
`SpeechClarity.Clear` and `Completeness.Complete` could return true because both have the code 90.
Compare ratings of the same type. Use the codes only when you intend to compare the numbers.

| Source | How to extract the value |
| --- | --- |
| `BehaviorFrequency`, `SpeechClarity`, `Completeness` | `rating.GetCategory()` or `(byte)rating` |
| `Binary`, `YesNo` | `answer.ToBoolean()` or `(bool)answer` |
| `Binary` as a numeric code | `(byte)answer` |
| `Count` | `count.GetCount()`, `(ulong)count` or `(long)count` |
| `Amount`, `Proportion`, `SignedRatio`, `Percent` | `(decimal)value` |
| `MeasurementLevel`, `YesNo`, `YesNoUnsure` | `(AsciiString)value` |

To compare a ratio and a percentage, convert to the same scale with `ratio.ToPercent() == percent`.
For example, a ratio of 0.5 is 50 percent. Casting to `decimal` preserves each number's original scale.

For a signed integer `quantity`, use `count - Count.FromValue(quantity)` for checked count arithmetic.
Use `(long)count - quantity` for a signed difference. A `uint` still converts implicitly to `Count`,
and a `bool` still converts implicitly to `Binary` or `YesNo`.

Review calls to overloaded methods such as `Convert.ToInt64` that also accept `object`. Passing a
wrapper directly can now select the object overload. Pass the extracted value to request numeric behavior.
Stored values, identifiers and repeatable hashes keep their existing representations.

## Upgrade from 0.3.0-preview.5

The packages now need Axiotypic `0.23.0`, so move every Axiotypic package that you reference to that version
too. It has breaking changes of its own, mostly in `Axiotypic.Numerics`, which its
[release notes](https://github.com/axiotypic/axiotypic-dotnet/releases/tag/v0.23.0) describe. Indelvi's public API
does not change. Compact JSON, manifests and repeatable hashes do not change either.

## Upgrade from 0.3.0-preview.4

The packages need Axiotypic `0.22.0`, so move every Axiotypic package that you reference to that version
too. Indelvi's API does not change. Compact JSON, manifests and repeatable hashes do not change either.

## Upgrade from 0.3.0-preview.3

Upgrade every Indelvi package at the same time. The recording and EF Core packages at `0.3.0-preview.3`
call conversions that `Indelvi.Observations.Abstractions` no longer has. If you upgrade the abstractions
alone, the EF Core identifier converters and `GetRepeatableHashCode` on an observation throw
`MissingMethodException`.

### Conversions of an identifier to a number

In version `0.3.0-preview.3` and earlier, C# converted a `MeasureId`, `ObservationId` or `PredecessorId`
to a `long` or `ulong` wherever a number was expected. It also compared two kinds of identifier by
number, so a measure's identifier could equal an observation's. Now code such as `long number = id` or
`measureId == observationId` does not compile. Use `id.ToInt64()` or a cast, or compare with another
identifier of the same type. The identifiers and stored data do not change.

The compiler does not find every case. A method that accepts any `object` as well as a number still
compiles, but it now receives the identifier and not its number. Look for calls such as these, and pass
`id.ToInt64()` instead:

- `Convert.ToInt64(id)`, and the other methods of `Convert` that return a number, throw
  `InvalidCastException`.
- `number.Equals(id)` is always false.
- `number.CompareTo(id)` throws `ArgumentException`.
- `Array.IndexOf(numbers, id)` always returns -1.
- `StringBuilder.Append(id)` now appends `<uninitialized>` for an uninitialized identifier. Use
  `id.ToInt64()` if the diagnostic needs a numeric zero.

### Axiotypic 0.21.0

Version `0.3.0-preview.4` moved from Axiotypic `0.19.0` to `0.21.0`. That renamed types that appear in
Indelvi's API:

- `AsciiString` and the hashing and conversion interfaces moved from `Axiotypic.Values.Primitives` to
  the `Axiotypic` namespaces of the `Axiotypic.Core` package.
- `MeasureCatalog.Variables` and `BindingManifest.Variables` return a `VariableCatalog`. Its name had a
  British spelling before.

[Axiotypic's release notes](https://github.com/axiotypic/axiotypic-dotnet/releases/tag/v0.21.0) list
every change. Compact JSON, manifests and repeatable hashes do not change.

## Build and test

Run these commands from the repository root.

```shell
dotnet build observations/observations.slnf
dotnet test --solution observations/observations.slnf --no-build
```

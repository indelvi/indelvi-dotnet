# Developmental measures and observations

A child practices for 90 seconds and says the same word twice. How should we store the
duration, distinguish the two attempts and decide which answers count toward a summary?
These are separate decisions. This guide follows them from a local measure through exchange
to analysis.

See the [published packages](../observations/README.md#published-packages) for the
.NET 11 recording, analysis and EF Core libraries and where to get them.
The [package guide](../observations/README.md) also covers local JSON and EF Core APIs.
For existing records, see the [migration and release guide](measurement-plan.md).
The [F# examples](measurement-fsharp.md) use the same registrations with measured decimals.

* [Record a duration and exchange it](#record-a-quantity-and-exchange-it)
* [Rate two attempts at a word](#bind-a-word-specific-rating)
* [Check incoming answers, batches and datasets](#exchange-and-loss-prevention)
* [Select eligible attempts and handle missing answers](#analysis-belongs-to-the-protocol)
* [Pair successes with opportunities](#align-attempts-and-pool-trials)

## What belongs in Indelvi?

| Decision | Where it lives | Example |
| --- | --- | --- |
| What values can the variable take? | `Axiotypic.Measurements` definition, scale and domain | Ordered speech clarity categories |
| What does this assessment ask? | Indelvi `Measure<TValue>` or `Measure<TValue, TParam>` | A particular wording, URI and local rating type |
| How was it administered? | Binding's `ProcedureKey` and the application's protocol | A single word, spoken without prompting |
| Who or what was assessed? | Case in `ExchangeScope` and optional target from the local parameter | Child 7, word 17 |
| Which attempt was this? | Source and record keys in `Axiotypic.Observations.ObservationContext` | Two attempts at word 17 have different record keys |
| Which attempts contribute? | Selection, alignment and coverage in `Indelvi.Observations.Numerics` | First eligible attempt per child and word |

In measure theory, a measure assigns non-negative sizes to measurable sets, gives the
empty set size zero and is countably additive on disjoint sets. An Indelvi measure
defines a question and its answers. A measurement level describes how those answers
can be compared. Neither a ratio scale nor a unit establishes that observations cover
disjoint sets. Two timers can cover the same minute. Two vocabulary lists can contain
the same word. A clarity rating of 90 ranks above 10. The ratio between those codes
has no interpretation as a ratio of clarity.

`IsExtensive` records a property of the local measure. The default aggregation rule is
descriptive, even for an extensive measure. To total durations or pool trials, declare
a protocol and supply evidence about the intervals or attempts being combined.

## Bindings and catalogs

Use `Indelvi.Observations.Exchange` on .NET 11 for the first two C# examples. Each code block
is a complete program. Unbound measures continue to work with the local factories and
serializers. A binding adds a checked route to a shared variable.

1. Choose a stable absolute URI for the local measure. Keep the archived declaration
   with its ID. Give an incompatible change of meaning or stored unit a new URI.
2. Choose the shared `DefinitionId` (key and revision) and a non-blank procedure key.
   Version the procedure when the administration rules change. Several procedures can
   use the same variable.
3. Create a `MeasureBinding` with one of its static methods and register it with
   `MeasureCatalog.Create`. The catalog checks the URI-derived ID, the closed JSON shape
   and the consistency of repeated declarations. Reuse the same target codec for duplicate
   registrations. Two decoder delegates can behave alike without comparing equal.
4. Pass the typed measure to `catalog.Resolve(measure)`. The catalog infers the stored type
   and checks the URI, measurement level, unit and `IsExtensive` flag. A change to one of
   these under the same ID gives `DefinitionConflict`. The name, statement and sequence
   can differ. Keep the returned handle for recording and exchange.

The handle exposes `Measure`, `Variable`, `ProcedureKey`, `Shape` and `Aggregation`.
Targeted handles also expose `Target`. If you have only the ID, specify the types, for
example `catalog.Resolve<Amount, decimal>(id)`. The ID overloads check the requested
types. Use `TryResolve` to distinguish `UnknownMeasure` from `ShapeMismatch`. Use
`catalog.Variables` for shared JSON.

Matching a key or a CLR storage type alone is insufficient. Exchange requires the same
definition ID and representation. This includes the scale, domain, unit, quantity kind
and applicable property and population. Keep the revision explicit when reading older data.

### Values and levels

| `MeasureBinding` factory | Local value | Shared storage and interpretation | Typed target available |
| --- | --- | --- | --- |
| `Duration` | `Amount` | `decimal` in a known duration unit | No |
| `AbsoluteCount` | `Count` | `ulong` from 0 through `Count.MaxCountValue` with implicit unit one | No |
| `Binary` | `Binary` | `bool`, false then true when ordered | Yes |
| `SpeechClarity` | `SpeechClarity` | `byte`, Unclear 10, Developing 50, Clear 90 | Yes |
| `Completeness` | `Completeness` | `byte`, Partial 10, Developing 50, Complete 90 | Yes |
| `BehaviorFrequency` | `BehaviorFrequency` | `byte`, Never 0, Emerging 10, Developing 50, Achieved 90 | Yes |

The five local levels nominal, ordinal, interval, ratio and absolute map by name to
`MeasurementScale`. The factory and shared definition check that the scale fits the
domain. Choose ordinal for ordered ratings and absolute for counts. A valid zero such
as Never is a present answer. A missing answer has a separate representation.

`Duration` and `SpeechClarity` also accept an existing `VariableDefinition<T>`.
Duration needs the same storage unit and scale and a numeric domain whose endpoints
fit `Amount`. Clarity requires compatible category keys, codes and ordering. Display
labels can be translated. The other factories construct the definition from its ID.
The table lists the available bindings. A local type or an EF converter alone does
not add an exchange route.

## Record a quantity and exchange it

The timer supplies seconds. This measure stores minutes. `KnownUnits` and
`DecimalQuantity` come from `Axiotypic.Values.Units`. The binding checks the unit at
setup and defines an inclusive range of 0 to 240 minutes.

```csharp
using System;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Indelvi.Observations;

var practice = new Measure<Amount>(
    new Uri("https://example.org/measures/practice-minutes"),
    MeasurementLevel.Ratio, "Practice", "Time spent practicing independently.",
    unit: "min", isExtensive: true);
var binding = MeasureBinding.Duration(practice, new DefinitionId("practice.duration", 1),
    procedureKey: "independent-v1", maximum: 240m);
var catalog = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding);
var handle = catalog.Resolve(practice);

var local = AssessmentRecording.RecordQuantity(handle,
    new DecimalQuantity(90m, KnownUnits.Second), TimeProvider.System);
var scope = new ExchangeScope("child-7", "timer-1");
var shared = ObservationExchange.Export(handle, local, scope);
var pair = ObservationExchange.Import(handle, shared, scope);

if (shared.Value != 1.5m || !pair.Local.Equals(local) ||
    !ReferenceEquals(ObservationExchange.Export(handle, pair), shared))
    throw new InvalidOperationException("The round trip lost information.");

var second = new DecimalQuantity(1m, KnownUnits.Second);
if (AssessmentRecording.TryRecordQuantity(handle, second, TimeProvider.System,
        out _, out var issue) || issue.ConversionError != ConversionError.Inexact)
    throw new InvalidOperationException("One second cannot be stored exactly in minutes.");
```

Recording calls `UnitConverter.TryConvertExact` before validating the converted value.
Export then uses the stored decimal directly. If single seconds matter, choose seconds
as the storage unit. For an earlier observation, pass `observedAt` before the clock.
For an archive with both times already recorded, use import or migration.

## Bind a word-specific rating

The local JSON shape selects the closed .NET types. The target codec selects a vocabulary
and converts a parameter to a shared key. This example sends two attempts for the same
word. The receiver can associate only the first position with a trusted case.

```csharp
using System;
using Axiotypic.Measurements;
using Indelvi.Observations;

var clarity = new Measure<SpeechClarity, WordId>(
    new Uri("https://example.org/measures/word-clarity"),
    MeasurementLevel.Ordinal, "Clarity", "How clearly was the word spoken?");
var shapes = ObservationShapeRegistry.Default.WithShapes(
    [ObservationShape.Create<SpeechClarity, WordId>(MeasureType.SpeechClarityWord)]);
var target = TargetCodec.Integer<WordId>("word-v1", id => new WordId(id));
var binding = MeasureBinding.SpeechClarity(clarity, new DefinitionId("speech.clarity", 1),
    procedureKey: "single-word-v1", target: target);
var catalog = MeasureCatalog.Create(shapes, binding);
var handle = catalog.Resolve(clarity);

var first = clarity.CreateObservation(new WordId(17), SpeechClarity.Clear);
var second = clarity.CreateObservation(new WordId(17), SpeechClarity.Developing);
var scope = new ExchangeScope("child-7", "clinic-1");
var shared = ObservationExchange.Export(handle, first, scope);
var batch = ObservationExchange.ExportBatch(handle, [first, second], _ => scope);
var report = ObservationExchange.ImportBatch(handle, batch, i => i == 0 ? scope : null);

var accepted = report.Rows[0];
var rejected = report.Rows[1];
if (shared.Value != 90 || shared.Context.TargetKey != "word-v1:17" ||
    !accepted.IsAccepted || !accepted.Imported.Local.Equals(first) ||
    rejected.IsAccepted || rejected.Issue.Code != AssessmentIssueCodes.UnknownScope)
    throw new InvalidOperationException("Unexpected rating or scope.");

public readonly record struct WordId(ulong Value) : IObservationParameter
{
    public MeasurementParameterType ParameterType => MeasurementParameterType.Integer;
    public ulong GetIntegerId() => Value;
    public ReadOnlySpan<char> GetTextId() =>
        IObservationParameter.ThrowParameterMismatchException<char[]>();
}
```

### Parameter identity

Use a non-blank scheme without a colon. Change it when the vocabulary's identifiers change
meaning. `TargetCodec.Integer` accepts unsigned invariant decimal identifiers from 0 to
9,007,199,254,740,991. It rejects padding such as `word-v1:017`. `TargetCodec.Text`
preserves the entire suffix, including leading zeros, case and embedded colons. Check the
length of the suffix against `IObservationParameter.MinTextLength` and
`IObservationParameter.MaxTextLength`. The current range is 1 to 16 UTF-16 code units.

The application supplies a deterministic decoder. Reject invalid identifiers with an
argument or format exception. Encoding checks that decoding recovers the parameter.
Decoding checks the canonical spelling. Use `TryEncode` and `TryDecode` when a rejected
identifier is expected. They return `false` for argument, format, overflow and parameter
type mismatch exceptions. On failure the key is null or the parameter has its default
value. Other decoder exceptions propagate to the caller.

For polymorphic local JSON, pass a resolver
or generated context to `shapes.CreateJsonOptions`. Include the closed measure and
observation types in any generated context. See [Add a parameter](../observations/README.md#add-a-parameter).

## Exchange and loss prevention

Use the local format for compact answers and the Axiotypic format to carry context
between systems. In polymorphic local JSON, `type` selects a measure and `d` selects
an observation. The following fields belong to the answer.

| Local field | Shared representation | Import check |
| --- | --- | --- |
| `i` | `RecordKey` | Canonical decimal spelling of a valid nonzero `ObservationId` |
| `m` | Registration selected by the receiver | Same definition and revision, representation and procedure |
| `p`, when present | `TargetKey` | Canonical key for the registered scheme, absent for plain answers |
| `t` | Effective instant | On or after 1 January 2000 UTC, whole milliseconds |
| `r`, when present | `RecordedAt` | Whole milliseconds, at most 60 seconds earlier than the effective instant |
| `v` | Present stored value | Valid for the variable and representable by the local type |

Every compact answer requires an explicit `v`, and targeted answers require an explicit
`p`. Zero can be a valid value or parameter identifier. Use the registry's `CreateJsonOptions`
with reflection or generated metadata to reject duplicate properties as well.

A compact answer carries neither the case and source nor the unit. Supply `ExchangeScope`
on export. On import obtain the expected scope independently, for example from the
assignment of a device to a participant. Copying the incoming case into the expected
scope would defeat the check. The binding supplies the procedure and stored unit.

Import restores the ID and UTC times without consulting a clock. Keep the imported pair.
Exporting the pair with the **same handle instance** preserves the original shared row,
including offsets and `ResultAt`. Exporting just `pair.Local` with a scope creates a
new shared row from the smaller set of local fields.

Use `TryRecordQuantity`, `TryExport` and `TryImport` to handle data errors. Inspect
`AssessmentIssue.Code` and `Path` for routing, `Message` for explanation and
`ConversionError` or `Validation` for underlying details. Compare `Code` with the constants
in `AssessmentIssueCodes`, which lists every code that Indelvi raises. A code can also come
from Axiotypic's validation of an answer against its definition. That issue keeps the
original in `Validation`. For example, keep an interval (`UnrepresentableTime`) or a missing
response (`MissingResult`) in its original form. Investigate `ScopeMismatch`,
`DefinitionConflict`, `ProcedureMismatch` or `InvalidTarget` before retrying.
`Resolve`, `RecordQuantity`, `Export`, `Import` and `ExportBatch` throw
`AssessmentIssueException` instead, an `ArgumentException` whose `Issue` describes the
fault. When `ExportBatch` rejects an answer, `RowIndex` identifies its zero-based position
in the source. Outside batch export, `RowIndex` is null. Invalid
registrations, such as a duration without a known duration unit, fail during setup.

### Batch and dataset exchange

Within a source, one record key identifies one attempt across cases, procedures,
definitions and batches. The key remains the decimal observation ID. A different
time, target or result under the same key is a conflict. Identical retransmissions
retain their positions in exchange and count once in cohort analysis.

Batch export rejects conflicting input. Imports check all rows with independently
verified scopes before returning compact answers. Every copy of a conflicting record
receives `RecordConflict`. An unknown or mismatched scope keeps its own diagnostic
and cannot invalidate another row. Each call checks its own input. Applications
combining separate imports must enforce the same rule across stored records.

Check `row.IsAccepted` before reading the result. Accepted rows have an `Imported`
pair for batch imports, a `Local` observation for dataset imports or a `Candidate` and
output coordinates for migration previews. Rejected rows always have an `Issue`.

* For one variable, `ExportBatch` retains input order and repeated attempts. Write with
  `ObservationJson.WriteBatch`. Read with `ObservationJson.ReadBatch<T>`, the trusted
  variables and `ObservationJsonLimits` for bytes, depth and row count. `ImportBatch`
  checks the definition even for an empty batch. Each `Rows` entry has its original
  `RowIndex` and either an `Imported` pair or an `Issue`. A null expected scope produces
  `UnknownScope`. Keep `Source` and use `IssueCounts` to review failures.
* For several variables, `ObservationDataset.Create` combines a variable catalog
  with batches. `ObservationJson.WriteDataset` and `ReadDataset` use a format 1 root.
  Use `CatalogJson` for a standalone shared catalog. An Indelvi receiver also needs
  the local mappings described by the [binding manifest](measurement-plan.md#binding-manifest).
* For incoming files, use `ObservationExchange.ImportDatasetAsync`.
  It verifies the manifest, bounds the dataset and checks every supplied definition,
  even one with no observations. A compatible subset is sufficient. A malformed file
  or incompatible catalog fails before row processing.
* The expected source must match both the manifest and the row. A batch may contain
  several procedures or target schemes. Each row must match one
  registration by definition, procedure and target scheme. An ambiguous match yields
  `AmbiguousBinding`. The callback receives zero-based batch and row indices. Inspect
  `DatasetImport.Rows` for `Local` or `Issue` and use the same indices in `Source` to
  recover the complete shared record. Persistence is an application decision.

## Analysis belongs to the protocol

Reference `Indelvi.Observations.Numerics` for this section. It adapts shared batches to
`Axiotypic.Measurements.Numerics` projections. You can analyze a missing answer or a
reported interval directly in a shared batch even when compact import would fail.

### Select attempts before handling missing answers

Pass an `AssessmentSelection` to `AssessmentCohort.Select(handle, batch, selection)`.
Supply the registered procedure, the full set of expected case keys and a predicate
over matching contexts. Include cases without data. An empty set selects nobody.
Supply a single canonical `targetKey` for a targeted handle and `populationKey` when
the definition requires it. To study several words, select a cohort for each word.

Selection checks the variable against the registration. The same source and record
keys with identical context and result count once. Conflicting copies fail. A second
record for the same case and target is a distinct attempt. If every child should have
equal weight, specify how to select one attempt per child or summarize within each child
first. A mean over all attempts gives more weight to children with more attempts.

Call `cohort.Project("clarity", policy)`. `Report.Rows` explains each original position
with `SourceIndex`, `Context`, any `MissingReason`, `Exclusion` and nullable `OutputIndex`.
`OtherCase`, `OtherProcedure`, `OtherTarget`, `Ineligible` and `Retransmission` are distinct
from an eligible missing answer. `Column.SourceIndices` maps outputs back to source rows.

| `MissingPolicy` | Effect on an eligible missing answer |
| --- | --- |
| `Omit` | Exclude it from the values and retain the reason in the report. |
| `Reject` | Raise `ProjectionException` with the source position. |
| `Preserve` | Retain a placeholder and a separate `Column.Present` bit where the placeholder is valid. |

Always check the presence mask before reducing preserved values. Zero is valid for
frequency and invalid for clarity. Use `Omit` or `Reject` for missing clarity ratings.
For Unclear and Clear, `Column.CategoryCounts()` includes the unused middle category
and gives `[1, 0, 1]`. `Column.TryQuantile(0.5, out var median)` gives the lower median
Unclear. There is no quantile for an empty column or one with retained missing values.

Keep decimal quantities exact for reductions. Use `ProjectDouble` for a consumer that
requires doubles. The approximation can collapse 1 and 1.0000000000000001 to the same
value. `Exact.Column` retains the original decimals and storage definition.

### Align attempts and pool trials

Two procedures may report successes and opportunities in different orders. An
`AttemptMap` names both procedures and maps each side's source and record to a common
attempt identifier. Use a trusted schedule or crosswalk. Here the only scheduled
attempt for each case is `a` and the record keys have a one-character procedure prefix.

```csharp
using System;
using System.Linq;
using Axiotypic.Measurements;
using Axiotypic.Measurements.Numerics;
using Axiotypic.Observations;
using Indelvi.Observations;
using Indelvi.Observations.Numerics;
using Shared = Axiotypic.Observations.Observation;

string[] cases = ["one", "two"];
const string protocol = "trials-v1";

AssessmentCohort<ulong> Counts(string procedure, params (string Case, ulong Value)[] rows)
{
    var measure = new Measure<Count>(new Uri("https://example.org/measures/" + procedure),
        MeasurementLevel.Absolute, procedure, "How many?", isExtensive: true);
    var binding = MeasureBinding.AbsoluteCount(measure, new DefinitionId(procedure, 1), procedure)
        .WithAggregation(AggregationRule.DisjointTrials(protocol));
    var catalog = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding);
    var handle = catalog.Resolve(measure);
    var batch = ObservationBatch.Create(handle.Variable, rows.Select(row =>
    {
        var context = new ObservationContext(row.Case, procedure[0] + "a",
            sourceKey: row.Case, procedureKey: procedure);
        return Shared.RecordStored(handle.Variable, context, row.Value);
    }));
    return AssessmentCohort.Select(handle, batch, new(procedure, cases, _ => true));
}

var hits = Counts("successes", ("one", 1), ("two", 9));
var trials = Counts("trials", ("two", 10), ("one", 2));
var map = new AttemptMap("successes", "trials", (_, key) => key[1..], (_, key) => key[1..]);
var alignment = AssessmentAlignment.Create(hits, trials, map);
var frame = alignment.Project("hits", "trials", MissingPolicy.Reject);
var coverage = new TrialCoverage(protocol, map,
    [new AttemptKey("one", null, "a"), new AttemptKey("two", null, "a")]);
var result = AssessmentSummary.PoolTrials(hits, trials, coverage);

if (alignment.Rows[0].RightIndex != 1 ||
    ((ColumnProjection<ulong>)frame.Columns[1]).Values[0] != 2UL ||
    result.Coverage != CoverageStatus.Complete ||
    result.PooledFraction != 10m / 12m || result.MeanSessionFraction != 0.70m)
    throw new InvalidOperationException("Unexpected pairing or denominator.");
```

The join uses **case, target and attempt**. An ambiguous key fails. In `alignment.Rows`
a null `LeftIndex` or `RightIndex` means there was no record on that side. `LeftMissing`
and `RightMissing` describe records with missing answers. `Matched` requires two records.
`Complete` also requires two present answers. The frame includes only matched rows and
`Omit` keeps complete pairs together. Frame source indices refer to `alignment.Rows`,
which links to both original batches. Keep column names distinct, including any
generated `.present` columns.

Pooling requires distinct extensive absolute counts with the same trial protocol.
The expected roster must cover the selected cases and target. Unexpected groups and
successes above opportunities fail. Check `Coverage`, `Absent` and `Alignment` for
unobserved, unmatched or incomplete groups. `ContributingCount` includes complete
zero-trial groups. `ZeroTrialCount` is how many of them the session mean leaves out.

* For the chance of success across all recorded trials, pool the counts. The fraction
  is (1 + 9) / (2 + 10), about 83%.
* For the average of the two session fractions, weight each nonempty session equally.
  The mean is (1/2 + 9/10) / 2, or 70%.

With no positive denominator the fractions are null. Keep the counts and coverage
alongside either summary.

### Durations, rates and vocabulary

* For an extensive ratio duration, apply `WithAggregation(AggregationRule.DisjointDurations(key))`
  before registration. Supply `DurationCoverage` with the same key, an expected window
  from `EffectiveTime.During` and a lookup from source and record to session interval.
  `AssessmentSummary.TotalDuration` checks each case separately. Intervals must lie
  within the window, match any reported interval and be long enough for the value.
  Adjacent intervals are allowed. Overlaps fail. Gaps, missing answers or absent cases
  give partial coverage. Report `Total` in its storage unit as a subtotal in that case.
* `AssessmentSummary.Rate(events, exposure)` requires a positive duration. Five events
  over two minutes give 2.5 per minute. Keep the exposure unit with the decimal result.
* `AssessmentSummary.DistinctTargets` unions canonical keys with qualifying present
  answers across compatible targeted cohorts. Use the same measure, definition,
  procedure, scheme, population and set of cases. Select a single case for a child's vocabulary.
  A word appearing in two sessions counts once.

Check a derived result against its own definition before recording it. A total across
several sessions can exceed the maximum for any single session.

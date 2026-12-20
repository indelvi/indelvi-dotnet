# Developmental measures and observations

**Indelvi API proposal.** Keep `Measure<TValue>`, `Observation<TValue>`, their parameterised
forms and compact JSON. Bind each local measure to an Axiotypic variable and a versioned
procedure when exchanging or combining answers. Applications that only record and read
local answers can keep using the [current API](../observations/README.md).

See the [implementation plan](measurement-plan.md) for dependencies and rollout, and the
[F# examples](measurement-fsharp.md) for measured input. The first C# example uses implemented APIs with
the [candidate packages](measurement-plan.md#package-decisions). The later examples show
proposed Indelvi calls. Each example uses synthetic records and stands alone.

## What belongs in Indelvi?

Consider “How clearly did this child say this word independently?” Three children can answer
the same question about the same word on several occasions. A different protocol could offer
a prompt. That difference can change the interpretation even when the possible ratings agree.

| Concept | Example | Authority |
| --- | --- | --- |
| Variable | Speech clarity, ordered codes 10, 50 and 90 | Axiotypic.Measurements describes the domain. Indelvi supplies the meanings. |
| Measure | Clarity of one word spoken independently | Indelvi supplies the URI, statement, level and typed factory. |
| Protocol | Which prompts, target words and attempts qualify | Indelvi or the application owns a versioned procedure key and rules. |
| Case | The child being assessed | The application supplies a case reference in a defined namespace. |
| Target | Word 17 in a particular vocabulary | An Indelvi parameter and its reversible identifier scheme. |
| Record | One answer on one occasion | Indelvi preserves its ID and timestamps. Axiotypic.Observations can carry the result and wider context. |
| Analysis | Distribution of ratings across eligible attempts | Indelvi selects comparable rows. Axiotypic.Numerics calculates summaries. |

A definition may be shared by several procedures. A parameter selects a target within a measure.
Creating one variable per word would duplicate the codebook and make cross-word analysis harder.
Likewise, subject identity should never be inferred from the target or the measure ID.

Measurement scale describes which comparisons a protocol supports. It cannot establish that
a total is meaningful. Adding event counts requires disjoint events, and a rating remains
ordinal even when its codes look evenly spaced. Reserve the mathematical notion of a measure
on sets for an analysis that specifies its sets and additivity.

## Using the implemented contracts

This fixed example shows the boundary that a binding should protect. In a .NET 11 console
application, reference Indelvi.Observations built with Values 0.3.0 and
Axiotypic.Observations 0.2.0 or the matching projection candidate. A local answer is recorded in minutes. A self-contained dataset then carries
the definition, answer and context through a bounded reader.

```csharp
using System;
using System.Globalization;
using System.IO;
using Axiotypic.Measurements;
using Axiotypic.Observations;
using Axiotypic.Values.Units;
using Local = Indelvi.Observations;

var practice = new Local.Measure<Local.Amount>(
    new Uri("https://example.org/measures/practice-v1"),
    Local.MeasurementLevel.Ratio, "Practice", "Time spent practising independently.",
    unit: "min", isExtensive: true);
var duration = Variable.Quantity(new DefinitionId("practice.duration", 1),
    MeasurementScale.Ratio, KnownUnits.Minute, new NumericDomain<decimal>(0m, 240m));
var input = new DecimalQuantity(90m, KnownUnits.Second);
var converted = UnitConverter.ConvertExact(input, KnownUnits.Minute);
duration.Validate(converted.Amount);
var local = practice.CreateObservation(new Local.Amount(converted.Amount));
var key = Local.ObservationId.ToInt64(local.Id).ToString(CultureInfo.InvariantCulture);
var context = new ObservationContext("child-7", recordKey: key,
    effective: EffectiveTime.At(local.Time), sourceKey: "timer-1",
    procedureKey: "independent-practice-v1", recordedAt: local.Recorded);
var row = Observation.RecordStored(duration, context, local.Value.GetAmount());
var batch = ObservationBatch.Create(duration, new[] { row });
var data = ObservationDataset.Create(VariableCatalogue.Create(duration), batch);

using var stream = new MemoryStream();
ObservationJson.WriteDataset(stream, data);
stream.Position = 0;
var limits = new ObservationDatasetLimits(65536, 16, 1, 0, 1, 1);
var copy = ObservationJson.ReadDataset(stream, limits);
var saved = ((ObservationBatch<decimal>)copy.Batches[0])[0];
if (saved.Value != 1.5m || saved.Context != context)
    throw new InvalidDataException();
```

Here the author has to keep the two unit declarations, procedure and case mapping consistent.
The reader assumes a known fixture with one decimal batch. Production import must check the
definition, procedure and allowed case before accepting a row. A standalone batch references
an external catalogue. Use that form only if both sides already have the same definitions.

## Record a quantity and exchange it

The measure fixes the stored unit. The binding supplies the procedure and upper bound in that
unit. A timer can supply a different source unit. The converted result remains an ordinary
`Observation<Amount>` that the current serializer can write.

```csharp
using System;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Indelvi.Observations;

var practice = new Measure<Amount>(
    new Uri("https://example.org/measures/practice-v1"),
    MeasurementLevel.Ratio, "Practice", "Time spent practising independently.",
    unit: "min", isExtensive: true);

var binding = MeasureBinding.Duration(
    practice, new DefinitionId("practice.duration", 1),
    procedureKey: "independent-practice-v1", maximum: 240m);

var catalogue = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding);
var duration = catalogue.Resolve<Amount, decimal>(practice.Id);

var input = new DecimalQuantity(90m, KnownUnits.Second);
Observation<Amount> local =
    AssessmentRecording.RecordQuantity(duration, input, TimeProvider.System);

var scope = new ExchangeScope("child-7", "timer-1");
var shared = ObservationExchange.Export(duration, local, scope);
var restored = ObservationExchange.Import(duration, shared, scope);
bool same = local.Equals(restored.Local); // true
decimal minutes = shared.Value;           // 1.5
```

`MeasureBinding.Duration` parses the measure's unit with `UnitCode.TryParse` and calls
`UnitCatalogue.Default.TryResolve(QuantityKind.Duration, code, out var unit, out var error)`.
It builds a `VariableDefinition<decimal>` with `Variable.Quantity`, the mapped scale, the resolved
storage unit and the permitted range. Check `maximum` with `Amount.IsValidValue`. Reject
unknown units, non-duration codes and declarations inconsistent with the protocol.
The caller has a single place to declare the storage unit.

`AssessmentRecording.RecordQuantity` calls `UnitConverter.ConvertExact` once. It validates the
converted `Amount` property of the quantity with `VariableDefinition<decimal>.TryValidate`
and the local wrapper before using the existing typed factory. For example, 300 seconds
converts to 5 minutes and passes. 14,460 seconds converts to 241 minutes and fails. One
second in minutes is inexact. Choose an explicit rounding policy upstream and retain the
input and policy in the import log, or design a new measure storing seconds.

`ObservationExchange.Export` uses the shared `Observation.RecordStored` path for an existing
answer. It must never convert the same number twice. Use the fully qualified shared type or
a namespace alias such as `using Shared = Axiotypic.Observations;` in a file that uses both APIs.

## Bind a word-specific rating

The application owns its parameter type. The existing shape registration determines how the
value and parameter travel in compact JSON. A target codec determines how the parameter travels
as a shared target key. The example uses a deliberately small word identifier.

```csharp
using System;
using Axiotypic.Measurements;
using Indelvi.Observations;

var clarity = new Measure<SpeechClarity, WordId>(
    new Uri("https://example.org/measures/word-clarity-v1"),
    MeasurementLevel.Ordinal, "Clarity", "How clearly was the word spoken?");

var shapes = ObservationShapeRegistry.Default.WithShapes(
    [ObservationShape.Create<SpeechClarity, WordId>(MeasureType.SpeechClarityWord)]);

var binding = MeasureBinding.SpeechClarity(
    clarity, new DefinitionId("speech.clarity", 1),
    procedureKey: "single-word-v1",
    target: TargetCodec.Integer<WordId>("word-v1", id => new WordId(id)));

var catalogue = MeasureCatalogue.Create(shapes, binding);
var rating = catalogue.Resolve<SpeechClarity, WordId, byte>(clarity.Id);
var local = clarity.CreateObservation(new WordId(17), SpeechClarity.Clear);
var scope = new ExchangeScope("child-7", "clinic-1");
var shared = ObservationExchange.Export(rating, local, scope);
var restored = ObservationExchange.Import(rating, shared, scope);

bool preserved = restored.Local.Equals(local); // true
byte code = shared.Value;                     // 90
string? targetKey = shared.Context.TargetKey;  // word-v1:17

public readonly record struct WordId(ulong Value) : IObservationParameter
{
    public MeasurementParameterType ParameterType => MeasurementParameterType.Integer;
    public ulong GetIntegerId() => Value;
    public ReadOnlySpan<char> GetTextId() => throw new NotSupportedException();
}
```

Use `shapes.ModifyJsonTypeInfo` and the closed derived types in the generated context for
polymorphic local JSON. Binding a definition does not add a discriminator. A production
`WordId` should enforce its vocabulary's permitted identifiers.

### Parameter identity

`TargetCodec.Integer<TParam>(string scheme, Func<ulong,TParam> decode)` reads the integer via
`IObservationParameter` and writes invariant decimal digits after a versioned prefix. Use a
matching `TargetCodec.Text<TParam>(string scheme, Func<string,TParam> decode)` for ordinal text.
Keep the prefix nonblank and free of colons. Split at the first colon and preserve the entire
text suffix, including embedded colons, case and leading zeroes. Reject noncanonical integer
spellings and values outside the [parameter bounds](../observations/src/Indelvi.Observations.Abstractions/IObservationParameter.cs).

The local bounds allow integer IDs from 0 through 9,007,199,254,740,991 and text IDs of 1
through 16 characters. An application can further restrict its valid word IDs.

A scheme identifies the vocabulary and identifier type. Give different vocabularies distinct
schemes. Check `Decode(Encode(p)).Equals(p)` and canonical re-encoding.
Reject a lossy codec. If a parameter needs more information, allow a custom reversible codec with
an explicit scheme. Current generic factories can accept a struct that lacks `IObservationParameter`.
Such a measure remains usable locally. The registered shape path requires that interface.
Decline a second parameter in the first exchange profile. Never silently drop `Parameter2`.

## Proposed public surface

Add the following surface to `Indelvi.Observations`. The types in the examples retain their
existing namespaces. In the abbreviated signatures, `TValue` is an Indelvi value, `TParam` is
a typed target and `TStored` is the shared primitive representation. Keep the existing generic
constraints on local types and require a non-null shared representation.

### Bindings and catalogues

```text
MeasureBinding.Duration(Measure<Amount> measure, DefinitionId id,
                        string procedureKey, decimal maximum) -> IMeasureBinding
MeasureBinding.SpeechClarity<TParam>(Measure<SpeechClarity,TParam> measure,
                        DefinitionId id, string procedureKey, TargetCodec<TParam> target)
                        -> IMeasureBinding
MeasureBinding.Duration(Measure<Amount> measure, VariableDefinition<decimal> variable,
                        string procedureKey) -> IMeasureBinding
MeasureBinding.SpeechClarity<TParam>(Measure<SpeechClarity,TParam> measure,
                        VariableDefinition<byte> variable, string procedureKey,
                        TargetCodec<TParam> target) -> IMeasureBinding

MeasureCatalogue.Create(ObservationShapeRegistry shapes, params IMeasureBinding[] bindings)
                        -> MeasureCatalogue
catalogue.Variables -> VariableCatalogue
catalogue.Resolve<TValue,TStored>(MeasureId id) -> RegisteredMeasure<TValue,TStored>
catalogue.Resolve<TValue,TParam,TStored>(MeasureId id)
                        -> RegisteredMeasure<TValue,TParam,TStored>
catalogue.TryResolve<...>(MeasureId id, out handle, out issue) -> bool
```

Expose `Measure`, `Variable`, `ProcedureKey` and `Shape` on each immutable handle and `Target`
on the parameterised form. Only a successfully checked catalogue can issue a handle. Provide
factories for each supported shape. The overloads taking `VariableDefinition<T>` let a caller
reuse a catalogue entry. For duration require the same scale, duration kind, exact stored
unit and a bounded numeric domain within the local range. For clarity require the prescribed
category keys, codes and ranks. Labels may be localised. Keep codecs for built-in values
internal and test both directions. Use the closed measure and observation types, including
the parameter type, for shape lookup. A byte alone cannot distinguish clarity from
completeness.

Keep three lookups distinct.

1. [ObservationShapeRegistry](../observations/src/Indelvi.Observations/ObservationShapeRegistry.cs)
   maps a wire discriminator to the corresponding closed CLR types.
2. Build `VariableCatalogue.Create` from the definitions. Use `TryGetDefinition` for
   untyped inspection and `TryResolve<TStored>(id, out var variable, out var issue)` for an
   exact key, revision and type. `DefinitionCompatibility.Compare` returns independent
   `HasSameId` and `HasSameRepresentation` flags. Require both. Inspect `Differences` for
   domain, rank, kind, unit, scale, property and population conflicts.
3. Indelvi `MeasureCatalogue` maps a local URI and `MeasureId` to one immutable combination of
   shared definition, procedure, target scheme, shape and aggregation rule. It owns the
   application-specific compatibility checks. It should never duplicate a domain validator.

Check both URI and numeric ID. Preserve [the existing derivation](../observations/src/Indelvi.Observations.Abstractions/MeasureId.cs)
and identity equality. Reject a collision, a second ID for a URI or an incompatible binding for
an existing ID. Re-registering an equivalent binding is idempotent. The shared catalogue retains the first
compatible definition. Translation and nominal display order may differ. Ordinal order is
part of the representation. A different scoring protocol or storage unit requires
a new local URI because compact rows carry no revision. Change the shared definition revision
when the representation changes. A different protocol using the same representation may reuse
that definition with a different procedure key.

Never choose the latest revision on import. The caller supplies a handle. A batch resolver can
select one only if the exact definition, procedure and target scheme identify a single binding.
A source-specific manifest must disambiguate other cases. A historical explicit ID that differs
from the derived ID needs an approved source mapping. Preserve its original ID on read.

### Values and levels

| Indelvi value | Shared representation | Protocol checks |
| --- | --- | --- |
| `Binary` | `Variable.Categorical<bool>` | Declare category meanings, order if any and which outcome is success. |
| `BehaviorFrequency` | `Variable.Categorical<byte>` | Never 0, Emerging 10, Developing 50, Achieved 90. Zero is a valid answer. |
| `SpeechClarity` | `Variable.Categorical<byte>` | Unclear 10, Developing 50, Clear 90. Reject the uninitialised value. |
| `Completeness` | `Variable.Categorical<byte>` | Partial 10, Developing 50, Complete 90. Same codes as clarity, different domain. |
| `Count` | `Variable.Numeric<ulong>` | Range 0 through `Count.MaxValue`. For absolute counts declare the entity and eligibility rule, with implicit one. |
| `Amount` | `Variable.Quantity` in decimal, or `Variable.Numeric<decimal>` for a unitless score | Intersect the protocol range with the nonnegative wrapper range. |
| `Proportion` | Decimal fraction in [0, 1] | Use `KnownUnits.Fraction` for a quantitative fraction. Percent is input or display. |
| `SignedRatio` | `Variable.Numeric<decimal>` in [−1, 1] | Require an interpretation of zero, endpoints and permitted comparisons. |

Use stable category keys such as `unclear`, `developing` and `clear` in declared rank order
for the clarity definition. Qualify them by definition ID. Never match by translated label.

The first six rows are the default local shapes. `Proportion` and `SignedRatio` implement the
value contract but have no default polymorphic shape. Require explicit registration or a later
reader upgrade. Do not assign new wire tags in this proposal. A future `YesNo` binding can
reuse a Boolean representation. `Percent` and `YesNoUnsure` are not observation value types. In particular, a genuine
“unsure” response is distinct from a refusal or an absent record.

Map the five [local levels](../observations/src/Indelvi.Observations.Abstractions/MeasurementLevel.cs)
by name to `MeasurementScale`. Preserve the local default checks, `StrongestLevel`, legacy name
converter and `RequiresUnit` constructor rules. Use `ScaleRules` for analytical capabilities.
A type ceiling allows a declaration. Only the protocol justifies it. Do not infer absolute
measurement from bounds or equal spacing from byte codes. A weaker analysis of a duration
preserves the original unit.

For legacy definitions distinguish an explicit code, implicit one, an inapplicable unit and an
unknown unit. An absolute count needs no stored code. A ratio fraction needs code `1` in a
new local definition. A historical `%` tag on a normalised fraction needs source review.
`Measure.IsValidUnit` remains a text check. An unknown historical unit permits local reading
but blocks quantitative exchange until reconciled. A count declared with a physical unit needs
an explicit mapping. The initial shared numeric count profile cannot preserve such a unit by
itself. Reject unsupported combinations rather than silently stripping the unit.

## Exchange and loss prevention

```text
AssessmentRecording.RecordQuantity(handle, DecimalQuantity input, TimeProvider clock)
    -> Indelvi.Observations.Observation<Amount>
ExchangeScope(string caseKey, string sourceKey)
ObservationExchange.Export(handle, local, ExchangeScope scope)
    -> Axiotypic.Observations.Observation<TStored>
ObservationExchange.Import(handle, shared, ExchangeScope expected)
    -> ImportedObservation<TLocal,TStored>
ObservationExchange.Export(handle, ImportedObservation<TLocal,TStored> imported)
    -> Axiotypic.Observations.Observation<TStored>
```

Provide typed overloads for both observation forms. The receiving application supplies an
expected case and source from its own trusted mapping. Require nonblank keys and compare
both ordinally before decoding a target. The handle supplies the exact procedure and allowed
target scheme. A case-specific operation must also check a requested target when given one.

Only the importer constructs `ImportedObservation`. It exposes immutable `Local` and `Source`
and retains the binding identity. Re-export with the same binding returns the original source,
including offsets and `ResultAt`. A correction is a separate operation. A bare local row lacks
this context. Keep the case and source association alongside compact rows in storage.

| Compact field | Shared field or source | Rule |
| --- | --- | --- |
| `d` | Binding's shape | Local discriminator. Check shape and wrapper before mapping. |
| `m` | Exact variable and procedure via catalogue | The numeric ID remains local. Preserve the catalogue revision with the dataset. |
| `i` | `Context.RecordKey` | Format `ObservationId.ToInt64` invariantly. On input parse digits, check `TryFromInt64` and require an exact spelling round trip. Scope by `SourceKey`. |
| `p` | `Context.TargetKey` | Required for parameterised shapes and absent for plain ones. |
| `t` | `Context.Effective` instant | The simple exchange path represents the time observed. Preserve UTC millisecond precision. |
| `r` | `Context.RecordedAt` | Preserve absence when the local recording was contemporaneous. Never substitute `ResultAt`. |
| `v` | Typed shared value | Validate the domain, then use the exact inverse wrapper conversion. |
| Caller and binding | `CaseKey`, `SourceKey`, `ProcedureKey` | Require explicit case and source. Verify the procedure and target scheme on return. |

A shared record may be valid yet have no compact representation. The first importer accepts
present results with an effective instant, a reversible record key and a compatible binding.
Use `EffectiveTime.At` for export. Keep unknown effective times and half-open intervals
from `EffectiveTime.During` in the shared dataset. An interval endpoint cannot supply `t`.

Reject sub-millisecond `t` or `r` before the local constructor truncates them. Reuse the
[stored-record constructors](../observations/src/Indelvi.Observations/Observation.cs) with
`(id, time, recorded, measureId, value)` or the parameter before the value. They normalise to
UTC, enforce the 2000 UTC observation floor and allow `t` to lead `r` by up to 60 seconds.
The declared `MinimumRecordedTime` is not a separate floor on this path. Reserve the clock,
new ID and `Create` or `CreateHistorical` factories for new recordings.

Represent a declined or uncollected result as a shared missing result. Retain it in the source
batch and exclusion report. Do not manufacture a compact row, a zero or a default rating.
An absent row is not evidence of a missed assessment without an expected case list.

Pair the throwing APIs with `TryRecordQuantity`, `TryExport` and `TryImport` returning a Boolean,
an output and a nullable `AssessmentIssue`. Include a stable reason, field path and optional row
index. Preserve upstream conversion and validation details. Distinguish `UnknownMeasure`,
`DefinitionConflict`, `ShapeMismatch`, `ScopeMismatch`, `ProcedureMismatch`, `InvalidTarget`,
`UnknownUnit`, `MissingResult`, `UnrepresentableTime` and `InvalidRecordKey`. Never include raw identifying
values in default diagnostic text.

### Batch and dataset exchange

Use the shared JSON contracts directly. The portable scalar set is `bool`, `byte`, `int`,
`ulong`, `decimal` and `string`. Custom domains need a separately designed portable mapping.
Do not use CLR type names to select a codec.

| Need | Write | Read |
| --- | --- | --- |
| Definitions alone | `CatalogueJson.Write(stream, catalogue)` | `CatalogueJson.Read(stream, limits)` with `CatalogueJsonLimits` |
| Ordered attempts for one definition | `ObservationJson.WriteBatch(stream, batch)` | `ReadBatch<TStored>(stream, variables, new ObservationJsonLimits(bytes, depth, rows))` |
| Definitions and heterogeneous batches | `ObservationJson.WriteDataset(stream, dataset)` | `ReadDataset(stream, new ObservationDatasetLimits(bytes, depth, definitions, categories, batches, rows))` |

Batch and dataset documents each require root `format` 1. Nested batches inherit the dataset
version. The standalone catalogue has its own version. Budget categories and rows across the
whole dataset. Validate before admitting any local results. Keep wire errors and their JSON
paths separate from protocol issues on well-formed rows.

For a single binding propose `ObservationExchange.ImportBatch(handle, batch, scopeForRow)`.
Use a `Func<int, ExchangeScope?>` to resolve each expected scope from a trusted list.
Treat an unresolved scope as an issue. Return an ordered report with one entry per source
index and either an imported pair or an issue.
Retain the batch even when every row is missing. To import an `ObservationDataset`, verify
its [binding manifest](measurement-plan.md#4-exchange-datasets-and-migrate-safely) and
catalogue first. A batch groups a definition. Its procedures, cases and targets may vary.
Route each row to exactly one binding or report ambiguity with batch and row indices. The
application chooses whether to persist a validated subset or reject the whole import.

## Analysis belongs to the protocol

Use the optional `Indelvi.Observations.Numerics` adapter to resolve a cohort before calling
`Axiotypic.Measurements.Numerics.MeasuredColumn`. Give it a handle, a batch and explicit case,
target, eligibility and missingness rules. Return the shared projection with selected source
indices, case and target keys, exclusion reasons, coverage and any denominator. Never treat
`ObservationEqualityComparer.Measurement` as evidence that two records belong to the same
child or that their coverage is disjoint.

### Declaring and applying a rule

Start with an optional `AggregationRule` on the binding. Use `binding.WithAggregation(rule)`
before registration to create a new binding. The default permits descriptive summaries within
the declared scale and authorises no total. `AggregationRule.DisjointDurations("session-v1")`
requires an extensive duration measure. The key identifies the protocol that defines a session.
Reject a rule that conflicts with the scale, kind or `IsExtensive` flag. A declaration cannot
establish that the particular rows being analysed meet its requirements.

Propose these entry points in the optional analysis package. Here `batch` is a shared
`ObservationBatch<TStored>`, and the handle determines the local measure and protocol.

```text
AssessmentCohort.Select(handle, batch, selection) -> AssessmentCohort<TStored>
cohort.Project(name, missingPolicy) -> AssessmentProjection<TStored>
projection.Column -> ColumnProjection<TStored>
projection.Report -> AssessmentReport
AssessmentSummary.TotalDuration(cohort, coverage) -> DurationSummary
AssessmentSummary.PoolTrials(successes, opportunities, coverage) -> TrialSummary
```

Make the selection specify case and target keys, procedure, eligibility and any population
grouping. Validate those keys before applying one missingness policy. Keep the shared column
projection and a report mapping each source index to inclusion or an exclusion reason.
Coverage supplies the expected cases and a mapping from source and record keys to disjoint
events or active intervals. Reject unknown overlap. A completeness claim also needs an expected
window or event set. A duration summary returns a quantity, contributing count and coverage
status. A trial summary returns both checked counts and an optional fraction. Join successes
and opportunities by case, target and trial group with an explicit mapping of their two
procedures. Array position and equal timestamps alone are insufficient.

### Projection contract

`ObservationBatch<TStored>` implements `IMeasuredValues<TStored>` in the projection candidate.
Constrain projected primitives to `notnull, IEquatable<TStored>`. For a single batch call
`MeasuredColumn.Project(batch, name, policy, selection)` directly.
Keep one eligibility bit per source row. Do not filter the batch first. `SourceIndices` maps
output rows to original positions. Recover the full reason or context from the source batch.

| Source row | Projection outcome | What the report retains |
| --- | --- | --- |
| Ineligible | `ExclusionReason.NotSelected` before testing presence | Protocol reason, such as wrong target |
| Eligible and missing, `Reject` | `ProjectionException.SourceIndex` | Which required result was missing |
| Eligible and missing, `Omit` | Excluded with `ExclusionReason.Missing` | Source index and the original `MissingReason` |
| Eligible and missing, `Preserve` | Row retained with `Present` false if the default is in-domain | Source index and reason, excluded from raw reductions |
| Eligible and present | Value and original index | Case, target, attempt and coverage evidence |

`MissingCount` counts selected missing results. `BehaviorFrequency.Never` is a valid zero.
`SpeechClarity` has no zero category, so preserving a missing clarity value fails. Use
`Omit` and the report for that question. Never add an artificial category. Apply `Present`
before running raw kernels. The projection's `CategoryCounts()` already skips missing slots
and includes unused levels. `TryQuantile(0.5, out var code)` on an ordered projection returns
false for empty input or retained missing values. Unclear and Clear yield Unclear under the
lower median convention. A numeric median would invent Developing.

For example, start with four clarity rows in this order.

| Index | Response | Selected | Result under `Omit` |
| --- | --- | --- | --- |
| 0 | Unclear (10) | Yes | Output row 0 |
| 1 | Declined | Yes | Missing |
| 2 | Clear (90) | Yes | Output row 1 |
| 3 | Unknown missing reason | No | Not selected |

Expect `SourceIndices` of `[0, 2]`, `MissingCount` of 1 and category counts of `[1, 0, 1]`.
The lower median is 10. Switching to `Preserve` fails at source index 1.

For complete arrays use `MeasuredColumn.Bind`. For aligned arrays with gaps use
`Project(definition, values, present, name, policy)`. Here `present` marks validity, whereas
a batch `selection` marks eligibility. Resolve repeated attempts by a declared rule, build
a keyed table with original batch and row references, then apply one common selection to
all columns. Distinguish a missing result from an unmatched join. `MeasuredFrame.Create`
checks source counts, retained indices and unique names including generated `.present`
columns. Equal indices in two unrelated batches cannot establish case identity.

Decimal projections keep exact stored numbers. Use `ProjectDouble` for an explicitly
approximate numeric analysis and report `ProjectionPrecision.Approximate`. Retain the
source definition and row mapping with the frame. Frame values alone cannot reconstruct
the assessment.

### Aggregation examples

Keep the following decisions explicit in Indelvi. Axiotypic supplies the arithmetic.

| Question | Evidence and result |
| --- | --- |
| Total practice | Require an extensive declaration and disjoint sessions. Two sessions of 90 s and 30 s give 2 min. Overlapping summary reports cannot establish a total. |
| Words spoken | Count disjoint utterances. Two raters may describe the same events. |
| Distinct words | Count the union of word keys. Totals for separate days lose overlap information. |
| Success per attempt | Preserve paired successes and opportunities for disjoint groups. Pool 1/2 and 9/10 as 10/12. |
| Mean session success | Equal session weights give 70% for those same data. Report the weighting and exclusions. |
| Rate | Divide total eligible events by total exposure in one unit. A zero denominator is undefined. |

Repeated attempts stay separate. Reconcile retransmissions by source and record key before
analysis. A conflicting duplicate needs an explicit correction decision. A known empty session,
a session with zero successes in five trials and an unreported session supply different evidence.
Report incomplete coverage as a subtotal. Use checked accumulation and validate a summary
separately before making it a new observation.

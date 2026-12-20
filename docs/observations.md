# Developmental measures and observations

**API proposal.** Keep today's typed measures, observations and compact JSON. Add a way to bind
a developmental measure to a shared variable and a protocol. Require that binding when importing,
combining or exporting answers. An application that only records and reads existing observations
can keep using the [current API](../observations/README.md).

See the [implementation plan](measurement-plan.md) for dependencies and rollout, and the
[F# examples](measurement-fsharp.md) for measured input. The Axiotypic APIs and new Indelvi calls
below are proposals. The examples use synthetic records. Run the C# examples separately.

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

Axiotypic.Observations.Observation<decimal> shared =
    ObservationExchange.Export(duration, local, caseKey: "child-7", sourceKey: "timer-1");

var restored = ObservationExchange.Import(duration, shared);
bool same = local.Equals(restored.Local); // true
decimal minutes = shared.Value;           // 1.5
```

`MeasureBinding.Duration` resolves the declared code as a duration through `UnitCatalogue.Default`.
It builds a `VariableDefinition<decimal>` with `Variable.Quantity`, the mapped scale, the resolved
storage unit and the permitted range. It checks `maximum` against `Amount`. It rejects an unknown
unit, a non-duration code and a declaration inconsistent with the duration protocol. The caller
has a single place to declare the storage unit.

`AssessmentRecording.RecordQuantity` calls `UnitConverter.ConvertExact` once. It validates the
converted value against the variable and the local wrapper before using the existing typed
factory. For the example, 300 seconds is valid because it converts to 5 minutes. 14,460 seconds
is 241 minutes and fails. One second in minutes is inexact. Choose an explicit rounding policy
upstream and retain the input and policy in the import log, or design a new measure storing seconds.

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
var shared = ObservationExchange.Export(rating, local, caseKey: "child-7", sourceKey: "clinic-1");
var restored = ObservationExchange.Import(rating, shared);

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
factories for each supported shape in the table below and an explicit binding path for existing
shared definitions. For custom wrappers require a pair of conversions between `TValue` and
`TStored`. Validate both directions against the wrapper and domain. Carry out shape lookup by
the closed measure and observation types, including the parameter type. A byte alone cannot
distinguish clarity from completeness.

Keep three lookups distinct.

1. [ObservationShapeRegistry](../observations/src/Indelvi.Observations/ObservationShapeRegistry.cs)
   maps a wire discriminator to the corresponding closed CLR types.
2. Axiotypic `VariableCatalogue` resolves a `DefinitionId` by key and revision. Use
   `DefinitionCompatibility.Compare` for domain, category order, quantity kind, unit and scale.
3. Indelvi `MeasureCatalogue` maps a local URI and `MeasureId` to one immutable combination of
   shared definition, procedure, target scheme, shape and aggregation rule. It owns the
   application-specific compatibility checks. It should never duplicate a domain validator.

Check both URI and numeric ID. Preserve [the existing derivation](../observations/src/Indelvi.Observations.Abstractions/MeasureId.cs)
and identity equality. Reject a collision, a second ID for a URI or an incompatible binding for
an existing ID. Re-registering an equivalent binding is idempotent. A translation or display
order change can leave identity intact. A different scoring protocol or storage unit requires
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

The first six rows are the default local shapes. `Proportion` and `SignedRatio` implement the
value contract but have no default polymorphic shape. Require explicit registration or a later
reader upgrade. Do not assign new wire tags in this proposal. `YesNo` can use a custom Boolean
binding. `Percent` and `YesNoUnsure` are not observation value types. In particular, a genuine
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
ObservationExchange.Export(handle, local, string caseKey, string sourceKey)
    -> Axiotypic.Observations.Observation<TStored>
ObservationExchange.Import(handle, shared)
    -> ImportedObservation<TLocal,TStored>
```

Provide typed overloads for both observation forms. `ImportedObservation` exposes `Local` and
`Source`. Retain the shared source because compact JSON has no fields for case, procedure or
result availability. Re-exporting an imported result must retain that context. A bare local
row is insufficient to reconstruct it. For a new local answer use the existing `Create` or
`CreateHistorical` factory. For restored data preserve the supplied ID and timestamps through
the existing validated rehydration path. Never create a new random ID or stamp the current time
during import.

| Compact field | Shared field or source | Rule |
| --- | --- | --- |
| `d` | Binding's shape | Local discriminator. Check shape and wrapper before mapping. |
| `m` | Exact variable and procedure via catalogue | The numeric ID remains local. Preserve the catalogue revision with the dataset. |
| `i` | `Context.RecordKey` | Invariant canonical digits, checked against `ObservationId` bounds and scoped by `SourceKey`. |
| `p` | `Context.TargetKey` | Required for parameterised shapes and absent for plain ones. |
| `t` | `Context.Effective` instant | The simple exchange path represents the time observed. Preserve UTC millisecond precision. |
| `r` | `Context.RecordedAt` | Preserve absence when the local recording was contemporaneous. Never substitute `ResultAt`. |
| `v` | Typed shared value | Validate the domain, then use the exact inverse wrapper conversion. |
| Caller and binding | `CaseKey`, `SourceKey`, `ProcedureKey` | Require explicit case and source. Verify the procedure and target scheme on return. |

A shared record may be valid yet have no compact representation. The first importer accepts
present results with an effective instant, a reversible record key and a compatible binding.
Normalise offsets to UTC and retain the source offset in `Source`. Reject sub-millisecond loss,
a time before 2000, an invalid observation/recording sequence, an unknown instant or an interval
with no independently supplied observation time. Apply the stored-record validation rules.
The live clock's future-time guard belongs to live recording. Keep interval coverage in the
containing assessment dataset. Never silently substitute a period endpoint for `t`.

Represent a declined or uncollected result as a shared missing result. Retain it in the source
batch and exclusion report. Do not manufacture a compact row, a zero or a default rating.
An absent row is not evidence of a missed assessment without an expected case list.

Pair the throwing APIs with `TryRecordQuantity`, `TryExport` and `TryImport` returning a Boolean,
an output and a nullable `AssessmentIssue`. Include a stable reason, field path and optional row
index. Preserve upstream conversion and validation details. Distinguish `UnknownMeasure`,
`DefinitionConflict`, `ShapeMismatch`, `ProcedureMismatch`, `InvalidTarget`, `UnknownUnit`,
`MissingResult`, `UnrepresentableTime` and `InvalidRecordKey`. Never include raw identifying
values in default diagnostic text.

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

Use `Bind` for complete columns and `Project` for a common validity mask. Use `ProjectDouble`
only with an explicit approximation request. Keep original decimal values. Pass full category
order to Numerics. For Unclear and Clear, `CategoryMedian()` selects Unclear under the lower
middle convention. A numeric median would invent Developing.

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

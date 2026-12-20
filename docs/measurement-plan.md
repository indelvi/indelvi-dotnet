# Implementing the Indelvi observation profile

**Proposed direction.** Keep Indelvi's developmental measures, typed answers, compact identifiers
and existing readers. Adopt the shared Axiotypic model through explicit bindings. The first
deliverable is a catalogue that can tell whether two sets of stored observations are safe to
interpret together. The next is unit-aware recording. General observation exchange and cohort
analysis follow when their dependencies are ready.

Read the [API proposal](observations.md) for the contracts and the [F# guide](measurement-fsharp.md)
for examples. The [current guide](../observations/README.md) continues to describe the
0.1.0 codebase. The Axiotypic APIs below are proposals. This plan adds no package
references or release commitments.

## Package decisions

| Project | Work in this repository | New upstream dependency when available |
| --- | --- | --- |
| `Indelvi.Observations.Abstractions` | Preserve public contracts, IDs, local levels, domain wrappers and legacy converters. | None for this design. Keep the current Values usage. |
| `Indelvi.Observations` | Add typed bindings, catalogue validation, protocol-aware recording and exchange alongside the current API. | Values unit APIs and Measurements first. Observations only at the exchange milestone. |
| `Indelvi.Observations.Numerics` | Optional project for cohort selection, coverage, alignment, exclusions and protocol-specific summaries. | Measurements.Numerics and the Numerics APIs used directly. |
| Existing test projects and F# consumers | Freeze old behaviour and exercise new and old clients together. | Exercise optional F# modules in test consumers only. |

This keeps the abstractions assembly implementable by existing applications. Once exchange
ships, installing the concrete library also brings in the shared recording library. Review the
dependency closure on the first packed candidate. If an actual recording-only deployment cannot
take that dependency, isolate `ObservationExchange` in a separate optional package before
publishing its signatures. Keep Numerics, modelling and FSharp.Core out of the recording path.

### Use the upstream contracts

| Upstream milestone | Consume here | Avoid duplicating |
| --- | --- | --- |
| Values units | `DecimalQuantity`, `UnitCatalogue`, `KnownUnits`, `UnitConverter` | Unit tables, conversion factors and rounding arithmetic |
| Measurements definitions | `VariableDefinition<T>`, `DefinitionId`, `ScaleRules`, `VariableCatalogue`, `DefinitionCompatibility` | Generic domains, category ordering and representation comparison |
| Observations recording | `Observation<T>`, `ObservationContext`, `EffectiveTime`, `MissingReason`, `ObservationBatch<T>` | A second generic record or missing-value hierarchy |
| Shared exchange | Catalogue and batch readers and writers | A competing general-purpose JSON envelope |
| Measurements.Numerics | `MeasuredColumn.Bind`, `Project` and `ProjectDouble` | Series storage, category kernels and decimal serialization |
| Optional Values.FSharp and Numerics.FSharp | `UnitBindings` and measured reductions | Local copies of SI units, conversion algorithms and general statistics |

The earlier plan considered extracting public Indelvi types. Keep the existing names and type
identities. A shared variable can be used by surveys without an observation factory. Indelvi's
[`IMeasure`](../observations/src/Indelvi.Observations.Abstractions/IMeasure.cs) has recording
methods and its wrappers implement a local value contract. Composition lets those APIs remain
stable while the shared definition can use ordinary CLR values.

## Delivery order

| Change | Prerequisite | Acceptance test |
| --- | --- | --- |
| 0. Freeze existing contracts | Current solution | Old binaries, source and JSON have a reproducible baseline. |
| 1. Bind rating definitions | Measurements candidate for a fixture, released dependency for production | The same code can denote clarity or completeness without confusing the two. |
| 2. Record quantities | 1 and released Values conversion APIs | Record 90 seconds as 1.5 minutes in the old format. |
| 3. Exchange observations | 1 and released shared Observations, plus 2 for quantities | A word-specific answer round-trips with its original identity and times. |
| 4. Exchange datasets | 3 and released shared exchange APIs | A new process can resolve the exact catalogue and detect a conflict. |
| 5. Analyse cohorts | 3 and released column adapter | Select eligible cases, retain excluded rows and report correct denominators. |
| 6. Roll out | Every milestone being shipped | Packed C# and F# consumers pass the compatibility matrix. |

Start 0 and define the protocol fixtures now. Share those synthetic cases with upstream design
review. Use a temporary consumer of candidate packages for feedback. Keep unreleased dependencies,
cross-repository project references and substitute Axiotypic types out of this solution. If an
upstream milestone slips, continue shipping the existing recording path and completed milestones.
Exact decimal frame export can wait independently of decimal recording.

## 0. Freeze existing contracts

1. Capture the public signatures, constructors, generic constraints, default interface methods,
   comparers and representative URI-derived IDs. Compile a small application against the previous
   assemblies for later binary compatibility tests.
2. Extend [MeasureScaleTests](../observations/test/Indelvi.Observations.Tests/MeasureScaleTests.cs),
   the shape coverage tests and observation JSON tests. Freeze the six built-in shapes, one word
   parameter, the old level names, a missing historical unit, a contemporaneous observation and
   a historical observation with a distinct recording time. Include reflected and generated readers.
3. Check `type` for measures and `d` for observations, with `i`, `m`, `t`, `r`, `p` and `v` as
   applicable. Preserve UTC millisecond precision, existing hash and equality rules, and the
   difference between uninitialised ratings and valid zeroes.
4. Add a characterisation case with the same URI for minute and second definitions. Existing
   equality by ID and grouping by measurement must stay unchanged. A separate catalogue test in
   milestone 1 rejects the conflicting definitions before their rows can be combined.

**Evidence so far.** A temporary prototype used the current Indelvi assemblies and minimal
versions of the proposed APIs. It preserved a word parameter and a historical recording time,
round-tripped a duration through the existing JSON reader, rejected 241 minutes against a
240-minute bound and refused a missing result. An F# client also round-tripped the duration.
The full catalogue, validation, exchange files and released dependencies still need these tests.

## 1. Bind rating definitions

Implement `MeasureBinding`, `MeasureCatalogue`, `RegisteredMeasure` and `TargetCodec<TParam>`
in the concrete project. Start with a word-specific clarity rating and a plain completeness
rating. Add binary responses, behaviour frequency, plain clarity and parameterised variants
using the same conversion contracts.

- Resolve each closed value and parameter pair through the supplied
  [shape registry](../observations/src/Indelvi.Observations/ObservationShapeRegistry.cs).
  Cross-check both derived CLR types and the discriminator. Reject an unregistered shape.
  Never guess by underlying measurement value kind. Require generated JSON metadata for every
  exchanged local shape when using a generated context.
- Map all five local levels explicitly and test their capability flags against the shared
  scale rules. Keep legacy strings and value-type ceilings local. Review the comment linking
  boundedness to absolute measurement in
  [MeasurementLevel](../observations/src/Indelvi.Observations.Abstractions/MeasurementLevel.cs).
  Preserve existing parsing and constructor behaviour.
- Build the shared variable catalogue from bindings. Index immutable entries locally by ID
  and URI. Compare representations with the shared compatibility report, then check procedure,
  shape, target scheme and aggregation protocol locally. Make admission atomic. Reject a second
  meaning for the same local ID even if two unit codes are convertible.
- Test a typed integer word key, an ordinal text key with leading zeroes, the same integer
  in two vocabularies, a lossy custom key and two parameter types with a shared identifier.
  Exercise the no-parameter path separately. Require explicit scheme registration on import.
- Keep translations separate from code identity. Test that changing a label leaves a binding
  compatible, that exchanging ordinal positions fails and that the value 90 maps to the
  correct local rating for each definition.

**Exit.** Attempting to use a completeness handle for a clarity row fails. An existing client
can still author a local measure and serialize an observation without creating a catalogue.

## 2. Record quantities

Add `AssessmentRecording.RecordQuantity` and its Try counterpart. Reuse
[the current factories](../observations/src/Indelvi.Observations/Observation.cs) and an
injected `TimeProvider`. Add a historical overload taking an explicit observation instant.
Resolve the storage unit, convert once, then check both the protocol bounds and the Indelvi
representation. On failure, return no observation.

| Input | Expected result |
| --- | --- |
| 90 s stored in minutes | 1.5 as `Amount`, no unit field added to the observation |
| 300 s with a 240 min maximum | 5 min, within range |
| 14,460 s with the same maximum | Out of domain after conversion |
| 1 s in minutes | Inexact. Require an explicit rounded input with provenance or a finer storage unit. |
| Kilograms for duration | Wrong quantity kind |
| Legacy duration without unit | Read locally, refuse quantitative exchange until reconciled |
| 75 percent of attempts | 0.75 as a normalised fraction, with the denominator carried separately when available |

Bind ordinary absolute counts as `ulong` with the existing JSON-safe upper limit. Require the
protocol to distinguish occurrences from distinct entities. Leave unusual count and signed-index
representations unresolved until a lossless mapping exists. Treat default registration of
`Proportion` and `SignedRatio` as a separate compatibility decision. If needed, survey custom
tags before allocating numbers and change both attribute lists, enum mappings, registry,
generated contexts and coverage tests together. Deploy readers first.

## 3. Exchange individual results

Implement `ObservationExchange` and `ImportedObservation<TLocal,TStored>` against the
[exchange mapping](observations.md#exchange-and-loss-prevention). Keep the import result paired
with its shared source. Use aliases for the two `Observation` types in implementation and tests.

1. Check definition identity, representation and procedure before converting any data. Verify
   the caller's source namespace, case and target scheme. A matching numeric ID alone cannot
   establish that two sources refer to the same record.
2. Map only present, representable results into local observations. Preserve ID, value,
   parameter, observed time and optional recording time. Use stored-record validation for
   restores. Never subject an old document to a new live capture clock.
3. Reject a period without an observation instant, sub-millisecond loss, an invalid key,
   a pre-2000 reading, a procedure mismatch and an unregistered target. Retain unknown times,
   missing reasons, explicit offsets, result availability and richer source metadata in the
   shared records. A rejected local projection must not erase the source.
4. Test one child with two attempts at the same target, a second child with the same target
   and one repeated transmission. Exercise a correction with the same record key but a changed
   value. Require a source decision before treating that as a replacement.

**Exit.** Round-trip all default shapes and one parameterised shape in both directions.
Compare every field because measurement equality ignores the answer and time. Verify precise diagnostics for lossy
mappings. No ID, time, target or missing value may be invented during a restore.

## 4. Exchange datasets and migrate safely

Use the shared catalogue and batch format for portable results. Supply a small Indelvi binding
manifest separately for applications that require local reconstruction. Version it independently
of the old compact payload and shared file format. Keep local measure definitions available
so their statements, names and sequence can be restored.

| Required manifest information | Purpose |
| --- | --- |
| Schema version, publisher or source namespace, immutable catalogue revision | Select the correct mapping before admitting rows. |
| Local measure URI, original ID and discriminator | Resolve the exact local definition and shape. |
| Shared definition key and revision, procedure key | Bind the correct representation and protocol. |
| Target scheme and codec revision when applicable | Reconstruct the typed parameter without ambiguity. |
| Aggregation rule and protocol reference | Identify eligible cases, counted entities and coverage requirements. |

For existing archives, inventory definitions by source and revision before reading all rows.
Classify them as compatible, convertible with documented units, conflicting or unresolved.
When the same ID was reused for minutes and seconds and the sources have been mixed, the numbers
cannot reveal their intended unit. Require source evidence or report the affected rows separately.

Dry-run the mapping and report counts by outcome. Load trusted codecs from the application,
never from CLR names in a file. Validate the manifest against both catalogues, then resolve
batches. Write new exports alongside the originals. Re-read them in a fresh process. Compare
IDs, source keys, value conversions, exclusions and timestamps. Switch writers only after all
target readers pass. Keep the original files and mapping revision for rollback.

## 5. Analyse a cohort

Add `observations/src/Indelvi.Observations.Numerics` and its matching `*.Tests` project only
when the shared column adapter can be consumed. Begin with a single question and target, then
support joint selections. Require explicit case alignment and an eligibility rule.

- Implement the [protocol checks](observations.md#analysis-belongs-to-the-protocol) before
  numeric reduction. Preserve all declared categories and source indices. Keep a missing answer
  distinct from `BehaviorFrequency.Never`. Exercise the lower-median convention with two ratings
  and an absent middle category.
- Require compatible units, an extensive declaration and proof of disjoint coverage before a
  total. Test adjacent periods, partial coverage, overlapping summaries and two observers of one
  event. Keep distinct words as sets until union. Report a subtotal when coverage is incomplete.
- Preserve successes and trials as aligned counts. Check 0 ≤ successes ≤ trials. Verify pooled
  10/12 and mean session rate 70%. Distinguish zero trials, zero successes and absent cases.
  Require a nonzero exposure for rates. Validate any derived result before writing it back.
- Keep decimals exact in storage. Use decimal spans where supported. Refuse an exact frame
  when decimal columns are unavailable. Preserve the original numbers and mark `ProjectDouble`
  as approximate. Test 1 and 1.0000000000000001. Verify an exact frame round trip when the
  corresponding Numerics release becomes available.

**Exit.** A projected cohort can be traced to its original rows and exclusion reasons.
A consumer of the core recording libraries acquires no Numerics dependency.

## 6. Release checks

Follow the [family layout](../README.md#layout-of-a-family). Update `Indelvi.slnx` and
`observations/observations.slnf` for new projects. Keep versions central and follow the
[dependency policy](../README.md#dependencies). Use the SDK named by `global.json`.

```shell
dotnet build Indelvi.slnx
dotnet test --solution Indelvi.slnx
dotnet build observations/observations.slnf
dotnet test --solution observations/observations.slnf --no-build
```

Test fresh C# and [F# consumers](measurement-fsharp.md#release-checks) of packed packages.
Run the old compiled client unchanged and build it again against the candidate. Check generated
and reflected JSON, trimming and a Native AOT smoke test for supported closed shapes. Verify
dependency closure and publish the migration notes with each change. Keep the package README
limited to available functionality.

## First pull requests

1. **Compatibility fixtures.** Freeze the old payloads, identity behaviour and conflicting
   duration case. Add the shared synthetic cases without referencing an unreleased package.
2. **Rating bindings.** Integrate the released Measurements catalogue and test clarity,
   completeness and reversible word identifiers.
3. **Duration recording.** Add the Values conversion path, precision diagnostics and F# example.
4. **Observation exchange.** Add the shared recording dependency when ready. Start with
   present results, then add batch import reports and the manifest.
5. **Cohort analysis.** Deliver category and trial projections before optional decimal frames.

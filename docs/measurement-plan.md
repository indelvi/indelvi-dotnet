# Implementing the Indelvi observation profile

The [API proposal](observations.md) keeps the existing recording model and adds explicit
bindings to the shared libraries. Begin with a small catalogue for two ratings and one
duration. A receiving application should be able to reject a conflicting definition or a
row for the wrong case before it creates a local record.

The [current guide](../observations/README.md) describes the existing API. The Axiotypic
contracts below have implementations. The Indelvi bindings, exchange and cohort APIs remain
proposed. This plan changes no dependencies or wire formats.

## Package decisions

Separate the versions needed for recording from those needed for the optional projection.
These are build and test targets. Confirm feed availability before adopting a version.

| Axiotypic package family | Version to exercise | Consumer |
| --- | --- | --- |
| Values, Values.Primitives, Values.Generators | 0.3.0 together | Update the three central 0.2.0 pins together. Keep the generator a build dependency. |
| Measurements and Observations | 0.2.0 | Definition, recording and bounded JSON contracts. A catalogue and exchange can ship without Numerics. |
| Measurements, Observations and Measurements.Numerics | 0.3.0-preview.1 together | Projection candidate with `IMeasuredValues<T>` and batches implementing it. |
| Numerics and Numerics.FSharp | 0.11.0 | Decimal series, frames and optional measured reductions for the projection candidate. |
| Values.FSharp | 0.3.0 | Optional measured quantity bindings in F# consumers. |

Use the matching 0.3.0-preview.1 packages for initial development. The 0.2.0 recording
contracts provide a compatibility target for tests, subject to package availability.
Verify the lowest supported recording graph independently.
Then restore the whole projection graph with matching Measurements and Observations.
Do not assume an older batch implements the new interface. If a single solution uses central
pins, test the lower bound in a separate packed consumer. The projection release needs the
corresponding Numerics packages on the feed first. Select compatible release versions before
shipping stable Indelvi packages and test the resolved dependency graph.

| Indelvi project | Responsibility | Direct dependencies to add |
| --- | --- | --- |
| `Indelvi.Observations.Abstractions` | IDs, wrappers, levels, legacy converters and existing interfaces | None. Keep shared definitions out of public interfaces here. |
| `Indelvi.Observations` | Bindings, catalogue, recording, target codecs and exchange | Values for units, Measurements for definitions, Observations at the exchange milestone |
| `Indelvi.Observations.EntityFrameworkCore` | Existing optional database conversions | None. Keep the database independent of the exchange schema. |
| `Indelvi.Observations.Numerics` | Optional selection, alignment, coverage and protocol summaries | Reference the concrete project and the shared Observations, Measurements, Measurements.Numerics and Numerics APIs used directly. |
| `Indelvi.Observations.FSharp.Tests` | Compile the [F# examples](measurement-fsharp.md) and exercise both directions | Test-only Values.FSharp and Numerics.FSharp alongside the libraries being tested |

Keep the exchange methods in the concrete package. They need the same validated handles and
local constructors as recording. The shared Observations library brings in Measurements and
Values, which binding already needs. The shared column adapter references Measurements and
Numerics. Only the optional Indelvi analysis project should bring in that adapter. Keep
modelling, EF Core and FSharp.Core out of the concrete recording dependency graph.

### Use the upstream contracts

| Implemented contract | Consume here | Avoid duplicating |
| --- | --- | --- |
| Values units | `DecimalQuantity`, `UnitCatalogue`, `KnownUnits`, `UnitConverter` | Unit tables, conversion factors and rounding arithmetic |
| Measurements definitions | `VariableDefinition<T>`, `DefinitionId`, `ScaleRules`, `VariableCatalogue`, `DefinitionCompatibility` | Generic domains, category ordering and representation comparison |
| Observations recording | `Observation<T>`, `ObservationContext`, `EffectiveTime`, `MissingReason`, `ObservationBatch<T>` | A second generic record or missing-value hierarchy |
| Shared exchange | `CatalogueJson`, `ObservationDataset`, `ObservationJson` and the bounded readers | A competing general-purpose JSON envelope |
| Measurements.Numerics | `MeasuredColumn.Bind`, `Project`, `ProjectDouble` and `MeasuredFrame.Create` | Series storage, category kernels and decimal serialization |
| Optional Values.FSharp and Numerics.FSharp | `UnitBindings` and measured reductions | Local copies of SI units, conversion algorithms and general statistics |

The earlier plan considered extracting public Indelvi types. Keep the existing names and type
identities. A shared variable can be used by surveys without an observation factory. Indelvi's
[`IMeasure`](../observations/src/Indelvi.Observations.Abstractions/IMeasure.cs) has recording
methods and its wrappers implement a local value contract. Composition lets those APIs remain
stable while the shared definition can use ordinary CLR values.

## Delivery order

| Change | Prerequisite | Acceptance test |
| --- | --- | --- |
| 0. Freeze existing contracts | Current solution and a separate Values 0.3 build | Existing clients, JSON and database conversions have a reproducible baseline. |
| 1. Bind ratings | 0 and Measurements | The same code can denote clarity or completeness without confusing the two. |
| 2. Record quantities | 1 and Values units | Record 90 seconds as 1.5 minutes in the old format. |
| 3. Exchange observations | 1 and Observations, plus 2 for quantities | A word-specific answer round-trips with its original identity and times. |
| 4. Exchange datasets | 3 and a versioned binding manifest | A new process resolves the exact catalogue and detects conflicts. |
| 5. Analyse cohorts | 3 and matching projection packages | Select eligible attempts, trace exclusions and report correct denominators. |
| 6. Roll out | Every milestone being shipped | Packed C# and F# consumers pass the compatibility matrix. |

Milestones 2 and 3 can proceed independently for durations and ratings. An in-memory cohort
can proceed in parallel with file exchange. Keep local trial packages in isolated consumers.
Avoid cross-repository project references or local stand-ins for shared types.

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
5. Exercise the optional EF Core converters with Values 0.3. Keep ID and count columns as
   signed 64-bit integers. Verify decimal column precision and scale with the actual provider.
   A compiled model may require `WithZeroSentinel` for the ID converters. Enforce nonzero
   stored identifiers and reject a sentinel as a record key. Keep case, source and catalogue
   revision alongside rows when needed for exchange.

**Compatibility checks with local packages.** The projection examples were first exercised
with Numerics 0.11.0-preview.1. Use 0.11.0 for the integrated build. Repeat these checks
with published packages before release.

- An isolated Indelvi build including the optional EF Core project passed all 611 tests
  after updating only the three Values pins to 0.3.0.
- The [C# example](observations.md#using-the-implemented-contracts) wrote and read a
  dataset with Measurements and Observations 0.2.0 and again with the projection candidates.
  The 0.2.0 consumer resolved no Numerics or F# dependency.
- An F# preview consumer read datasets from both versions, round-tripped a standalone
  batch and verified a measured mean. The compiler rejected seconds passed to the minutes
  binding. A separate C# fixture verified the [clarity projection](observations.md#projection-contract),
  including the invalid zero placeholder.

## 1. Bind rating definitions

Implement `MeasureBinding`, `MeasureCatalogue`, `RegisteredMeasure` and `TargetCodec<TParam>`
in the concrete project. Start with a word-specific clarity rating and a plain completeness
rating. Add binary responses, behaviour frequency, plain clarity and parameterised variants
using the same conversion contracts. Put the public factories and handles in the concrete
project. Keep an internal mapping per closed shape with validation, encode and decode
operations. Validate setup once when building the catalogue and check each answer on use.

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
- Verify the shared compatibility flags independently. Equal representations with different
  revisions require explicit mapping. Test a change in property or population metadata,
  a conflicting definition under the same key, and an ambiguous procedure across bindings.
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
representation. On failure, return no observation. Use `UnitConverter.TryConvertExact` and
retain `ConversionError` on the issue. A domain failure after conversion should carry the
upstream `ValidationIssue`. Reserve `Observation.RecordQuantity` for a fresh shared input
and `Observation.RecordStored` for the already converted local answer.

| Input | Expected result |
| --- | --- |
| 90 s stored in minutes | 1.5 as `Amount`, no unit field added to the observation |
| 300 s with a 240 min maximum | 5 min, within range |
| 14,460 s with the same maximum | Out of domain after conversion |
| 1 s in minutes | Inexact. Require an explicit rounded input with provenance or a finer storage unit. |
| Kilograms for duration | Wrong quantity kind |
| Legacy duration without unit | Read locally, refuse quantitative exchange until reconciled |
| 75 percent of attempts | 0.75 as a normalised fraction, with the denominator carried separately when available |

Bind ordinary absolute counts as `ulong` with upper limit `Count.MaxValue`
(9,007,199,254,740,991). Require the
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
   the expected `ExchangeScope` independently of the incoming row. Reject case and source
   mismatches even when the numeric ID is familiar. Check the versioned target scheme.
2. Map only present, representable results into local observations. Preserve ID, value,
   parameter, observed time and optional recording time. Use stored-record validation for
   restores. Test the 60-second tolerance at the boundary and one millisecond beyond it.
   Reject noncanonical record keys including leading zeroes and values outside the ID range.
3. Reject a period without an observation instant, sub-millisecond loss, an invalid key,
   a pre-2000 reading, a procedure mismatch and an unregistered target. Retain unknown times,
   missing reasons, explicit offsets, result availability and richer source metadata in the
   shared records. A rejected local projection must not erase the source.
4. Test one child with two attempts at the same target, a second child with the same target
   and one repeated transmission. Exercise a correction with the same record key but a changed
   value. Require a source decision before treating that as a replacement.

**Exit.** Round-trip all default shapes and one parameterised shape in both directions.
Compare every field because measurement equality ignores the answer and time. Re-export an
imported pair and compare original offsets and `ResultAt` explicitly. Verify diagnostics for
lossy mappings. No ID, time, target or missing value may be invented during a restore.

## 4. Exchange datasets and migrate safely

Use [bounded batch and dataset exchange](observations.md#batch-and-dataset-exchange).
Run `CatalogueJson.CheckPortable` before writing. Construct `ObservationDataset.Create`
with the shared catalogue and typed batches. Supply a separate binding manifest only for
local reconstruction. Version it independently of compact payloads and shared JSON. Keep
the local definitions so statements, names and sequence can be restored.

| Required manifest information | Purpose |
| --- | --- |
| Schema version, publisher or source namespace, immutable catalogue revision | Select the correct mapping before admitting rows. |
| Local measure URI, original ID and discriminator | Resolve the exact local definition and shape. |
| Shared definition key and revision, procedure key | Bind the correct representation and protocol. |
| Target scheme and codec revision when applicable | Reconstruct the typed parameter without ambiguity. |
| Aggregation rule and protocol reference | Identify eligible cases, counted entities and coverage requirements. |

Test standalone batch and self-contained dataset format 1 independently of catalogue
versioning. Reject missing, duplicate and unknown versions. Test limits exactly at and above
each threshold, including cumulative categories and rows. Cover a wrong primitive type,
inexact decimal, unknown revision and repeated target. Require a deterministic report for
a mixed-procedure batch. Reject malformed documents before writing any local records.
For well-formed rows without compact equivalents, retain the original source and record
the batch index, row index and reason. Report counts without exposing identifying values.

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
- Pass a full-length eligibility array to `MeasuredColumn.Project` and verify the row map
  for two attempts, one excluded target and one declined response. Test `Omit`, `Reject`
  and `Preserve`. A retained missing frequency and a genuine Never have distinct validity.
  Preserving a missing clarity code must fail because zero lies outside its domain.
- Include two batches with identical positions and reversed case order. Detect that mismatch
  before calling `MeasuredFrame.Create`. Align by case, target and attempt under an explicit
  protocol mapping. Reject ambiguous matches, retain both original positions and report
  absent rows separately. Test generated `.present` column name collisions.
- Require compatible units, an extensive declaration and proof of disjoint coverage before a
  total. Test adjacent periods, partial coverage, overlapping summaries and two observers of one
  event. Keep distinct words as sets until union. Report a subtotal when coverage is incomplete.
- Preserve successes and trials as aligned counts. Check 0 ≤ successes ≤ trials. Verify pooled
  10/12 and mean session rate 70%. Distinguish zero trials, zero successes and absent cases.
  Require a nonzero exposure for rates. Validate any derived result before writing it back.
- Project decimal values exactly and round-trip the frame through Numerics JSON. Test 1 and
  1.0000000000000001. A requested `ProjectDouble` can collapse those values. Retain the
  original decimal column, its unit and source indices alongside the approximate result.
  Keep metadata and provenance outside the frame when saving a report.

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

1. **Compatibility and Values.** Freeze the compact fixtures and compiled client. Update
   the three central Values pins together once packages are available. Run the persistence
   tests. Keep the public Indelvi surface unchanged.
2. **Rating bindings.** Reference Measurements from the concrete project. Implement the
   catalogue, two ratings, typed lookups and reversible word keys. Test conflicting IDs
   and equivalent definitions independently.
3. **Duration recording.** Add explicit units, exact conversion diagnostics, clock tests
   and the F# test project. Verify that existing local JSON stays byte-compatible.
4. **Individual exchange.** Add Observations, trusted scopes, typed import results and
   source-preserving re-export. Include present, missing and unrepresentable cases.
5. **Dataset exchange.** Add manifest validation, limits, import reports and a migration
   dry run with mixed historical definitions.
6. **Cohort analysis.** Add the optional Numerics adapter with selection, validity,
   cross-batch alignment, category statistics, decimal frames and coverage tests.

# F# units for measurements and observations

Use `decimal<s>` at the timer boundary, `DecimalQuantity` when crossing into .NET and
a checked storage unit when reading a result. F# erases the unit annotation. The shared
variable carries the runtime meaning of the stored number. An Indelvi `Amount` on its own
cannot tell the reader whether 1.5 means minutes or seconds.

## Reading and projecting recorded quantities

This example runs with the [candidate versions](measurement-plan.md#package-decisions).
Reference `Axiotypic.Observations`, `Axiotypic.Measurements.Numerics`,
`Axiotypic.Values.FSharp` and `Axiotypic.Numerics.FSharp` in a .NET 11 F# console application.
It uses only implemented APIs. The three synthetic rows each represent one eligible child.
The question is the mean time among children who answered. A decline stays in the batch.

```fsharp
open System.IO
open Microsoft.FSharp.Data.UnitSystems.SI.UnitSymbols
open Axiotypic.Measurements
open Axiotypic.Measurements.Numerics
open Axiotypic.Numerics
open Axiotypic.Numerics.FSharp
open Axiotypic.Observations
open Axiotypic.Values.FSharp
open Axiotypic.Values.Units

let duration =
    Variable.Quantity(DefinitionId("practice.duration", 1), MeasurementScale.Ratio,
                      KnownUnits.Minute, NumericDomain<decimal>(0M, 240M))

let timer (seconds: decimal<s>) =
    UnitBindings.ofDecimal UnitBindings.seconds seconds

let record key seconds =
    Observation.RecordQuantity(duration, ObservationContext(key), timer seconds)

let rows =
    [| record "child-7" 90M<s>
       Observation.Missing(duration, ObservationContext("child-8"), MissingReason.Declined)
       record "child-9" 30M<s> |]
let batch = ObservationBatch.Create(duration, rows)
let column = MeasuredColumn.Project(batch, "practice", MissingPolicy.Omit)
let storage = nonNull column.SourceDefinition.StorageUnit
let samples: decimal<minute> array =
    column.Values
    |> Seq.map (fun value -> UnitBindings.inExact UnitBindings.minutes (DecimalQuantity(value, storage)))
    |> Seq.toArray

let mean =
    if samples.Length = 0 then None else Some (Measured.meanDecimal samples)

if mean <> Some 1M<minute> || Seq.toList column.SourceIndices <> [0; 2] then
    failwith "Unexpected mean or source positions"

let skipped = batch[column.Exclusions[0].SourceIndex]
if skipped.Reason.Value <> MissingReason.Declined then failwith "Missing reason lost"

let readBack () =
    use output = new MemoryStream()
    ObservationJson.WriteBatch(output, batch)
    output.Position <- 0L
    let catalogue = VariableCatalogue.Create(duration)
    ObservationJson.ReadBatch<decimal>(output, catalogue, ObservationJsonLimits(65536, 16, 3))

let copy = readBack ()
if copy.Count <> 3 || copy[0].Value <> 1.5M then failwith "Batch changed"
match UnitBindings.tryInExact UnitBindings.minutes (timer 1M<s>) with
| Error ConversionError.Inexact -> ()
| _ -> failwith "Expected one second in minutes to be inexact"
```

The stored values are 1.5 and 0.5 minutes. The mean is one minute across two answers.
The exclusion still points to the second child. If everyone declines the mean is `None`.
A different eligibility rule or repeated attempts require the
[cohort checks](observations.md#analysis-belongs-to-the-protocol) before this reduction.

`UnitBindings.ofDecimal` couples a measured number to its source unit. `inExact` checks the
runtime unit before returning a measured number. Reuse the companion's `minute` type. For
untrusted input, handle the `Result` from `tryInExact` or the issue from
`Observation.TryRecordQuantity`. One second has no finite decimal representation in minutes.
Record seconds in a suitable definition or make rounding an explicit, traceable decision.

The standalone file records a definition reference. The receiver must supply the corresponding
catalogue. Use `ObservationJson.WriteDataset` and `ReadDataset` with explicit dataset limits
for a self-contained exchange. Keep the original batch for missing reasons and provenance.

## Proposed Indelvi binding

The following fragment depends on the [proposed API](observations.md#proposed-public-surface).
Use the `timer` function above and a local `practice` measure with unit `"min"` as in the
[duration example](observations.md#record-a-quantity-and-exchange-it).

```fsharp
open System
open Indelvi.Observations

let binding =
    MeasureBinding.Duration(practice, DefinitionId("practice.duration", 1),
                            "independent-practice-v1", 240M)
let measures = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding)
let handle = measures.Resolve<Amount, decimal>(practice.Id)
let recordTimer (elapsed: decimal<s>) =
    AssessmentRecording.RecordQuantity(handle, timer elapsed, TimeProvider.System)

let local = recordTimer 90M<s>
let scope = ExchangeScope("child-7", "timer-1")
let shared = ObservationExchange.Export(handle, local, scope)
let restored = ObservationExchange.Import(handle, shared, scope)

if local.Value.GetAmount() <> 1.5M || not (local.Equals(restored.Local)) then
    failwith "Local duration changed"
```

Use `AssessmentRecording` when creating a local answer. The direct shared example uses
`Observation.RecordQuantity` for the same conversion on a different recording path. Export
uses `RecordStored` because the local value already has the storage unit. The scope comes
from the receiving application. Do not derive it from the incoming row.

## Where the F# code belongs

- Values.FSharp supplies measured bindings. Numerics.FSharp supplies measured reductions.
  Reapply a unit only after inspecting the source definition. Keep decimal data for exact
  storage and request an approximate projection explicitly when an algorithm needs doubles.
- Indelvi exposes the same .NET handles, methods and issues to both languages. Start with a
  compiled test consumer in `observations/test/Indelvi.Observations.FSharp.Tests`.
  Keep FSharp.Core and both companion packages out of the C# recording dependencies.
- Indelvi owns eligibility, attempt identity and aggregation rules. A measured mean has the
  right unit even if the caller counted the same attempt twice.

## Release checks

1. Compile the first example against the packed candidates. In a separate negative fixture
   compile `UnitBindings.ofDecimal UnitBindings.minutes 90M<s>`. Expect FS0001 identifying
   `decimal<minute>` and `decimal<s>`. A missing assembly cannot satisfy that test.
2. Write in F# and read in C#, then reverse the direction. Compare IDs, target, case, value,
   unit, definition revision, effective instant and recording time. Preserve missing reasons.
3. Test kilograms supplied as a duration at runtime, bounds after conversion, one second in
   minutes, a mismatched target scheme and the wrong expected case. Compile the Indelvi
   fragment when the proposed handles ship.
4. Check valid zero and missing separately. Project ordinal ratings in both languages and
   compare category keys, excluded indices and the lower median. Reject a retained missing
   placeholder when zero falls outside the domain.

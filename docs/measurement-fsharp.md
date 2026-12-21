# F# units for measurements and observations

Use F# units of measure to check the inputs and results of F# functions. The unit
annotation on `decimal<s>` is erased at runtime. `UnitBindings.ofDecimal` carries
the unit into a `DecimalQuantity`. A registered measure supplies the storage unit.
On the way back, `UnitBindings.inExact` checks the conversion before returning a
measured decimal.

Each example is a complete `Program.fs` for a .NET 11 console project. The examples fail if the
observed results change. They follow the source tree: `Indelvi.Observations.Exchange` is not yet
published, and the published `Indelvi.Observations.Numerics` `0.2.0-preview.1` predates it. Until
the next release, reference the Exchange and Numerics projects from a clone of this repository,
restored as its [dependencies](../README.md#dependencies) describe. Take the F# dependencies from
[the package decisions](measurement-plan.md#package-decisions) and run `dotnet run` in the project
directory.

## Record seconds and exchange minutes

Reference `Indelvi.Observations.Exchange` and `Axiotypic.Values.FSharp`. The timer function
accepts seconds. The registered assessment stores up to 240 minutes. The same
`AssessmentRecording` and `ObservationExchange` methods serve C# and F# callers.

```fsharp
open System
open Microsoft.FSharp.Data.UnitSystems.SI.UnitSymbols
open Axiotypic.Measurements
open Axiotypic.Values.FSharp
open Axiotypic.Values.Units
open Indelvi.Observations

let practice =
    Measure<Amount>(Uri "https://example.org/measures/practice-minutes",
                    MeasurementLevel.Ratio, "Practice", "Time spent practicing independently.",
                    unit = "min", isExtensive = true)

let binding =
    MeasureBinding.Duration(practice, DefinitionId("practice.duration", 1), "independent-v1", 240M)

let catalog = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding)
let handle = catalog.Resolve<Amount, decimal>(practice.Id)
let timer (elapsed: decimal<s>) = UnitBindings.ofDecimal UnitBindings.seconds elapsed
let scope = ExchangeScope("child-7", "timer-1")

let local = AssessmentRecording.RecordQuantity(handle, timer 90M<s>, TimeProvider.System)
let batch = ObservationExchange.ExportBatch(handle, [| local |], fun _ -> scope)
let report = ObservationExchange.ImportBatch(handle, batch, fun _ -> scope)
let pair = nonNull report.Rows[0].Imported
let stored = DecimalQuantity(pair.Local.Value.GetAmount(), nonNull handle.Variable.StorageUnit)
let elapsed: decimal<s> = UnitBindings.inExact UnitBindings.seconds stored

if batch[0].Value <> 1.5M || elapsed <> 90M<s> || pair.Local <> local then
    failwith "Expected a lossless duration round trip."

let ok, row, issue = AssessmentRecording.TryRecordQuantity(handle, timer 1M<s>, TimeProvider.System)
if ok || not (isNull row) || (nonNull issue).ConversionError.Value <> ConversionError.Inexact then
    failwith "Expected an inexact conversion and no local answer."
```

F# exposes the two output parameters of `TryRecordQuantity` as part of the returned
tuple. Only read the issue on failure. The example expects a specific conversion
failure. In an application, also handle domain validation and check each import row's
`Issue` before using `Imported`. Use an independent index-to-scope mapping when a batch
contains several participants.

### Check the unit boundary

In a copy of the example, add `let invalid = UnitBindings.ofDecimal UnitBindings.minutes 90M<s>`.
The compiler should report FS0001 because the minutes binding expects `decimal<minute>`.
Remove the invalid line before running the example again. The expression `timer 1M<s>`
is well typed. Its conversion fails at runtime because one second cannot be stored
exactly as a decimal number of minutes.

Use the unit from the registered variable when reading an `Amount` or projected
decimal. Adding a unit annotation to an arbitrary stored number would skip that check.

## Compute a measured mean

Reference `Indelvi.Observations.Numerics`, `Axiotypic.Values.FSharp` and
`Axiotypic.Numerics.FSharp`. This example works directly with a shared batch so that
a declined attempt remains available for analysis. Opening `Axiotypic.Observations`
last selects its `Observation` factory.

```fsharp
open System
open Microsoft.FSharp.Data.UnitSystems.SI.UnitSymbols
open Axiotypic.Measurements
open Axiotypic.Measurements.Numerics
open Axiotypic.Numerics.FSharp
open Axiotypic.Values.FSharp
open Axiotypic.Values.Units
open Indelvi.Observations
open Indelvi.Observations.Numerics
open Axiotypic.Observations

let practice =
    Measure<Amount>(Uri "https://example.org/measures/practice-minutes",
                    MeasurementLevel.Ratio, "Practice", "Time spent practicing independently.",
                    unit = "min", isExtensive = true)
let procedure = "independent-v1"
let binding = MeasureBinding.Duration(practice, DefinitionId("practice.duration", 1), procedure, 240M)
let catalog = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding)
let handle = catalog.Resolve<Amount, decimal>(practice.Id)

let context child record =
    ObservationContext(child, record, sourceKey = "timer-1", procedureKey = procedure)

let timed child record (elapsed: decimal<s>) =
    let quantity = UnitBindings.ofDecimal UnitBindings.seconds elapsed
    Observation.RecordQuantity(handle.Variable, context child record, quantity)

let rows =
    [| timed "a" "1" 90M<s>
       Observation.Missing(handle.Variable, context "b" "2", MissingReason.Declined)
       timed "c" "3" 30M<s> |]
let batch = ObservationBatch.Create(handle.Variable, rows)

let project cases =
    let selection = AssessmentSelection(procedure, cases, fun c -> c.SourceKey = "timer-1")
    AssessmentCohort.Select(handle, batch, selection).Project("practice", MissingPolicy.Omit)

let meanMinutes (projection: AssessmentProjection<decimal>) : decimal<minute> option =
    let unit = nonNull projection.Column.SourceDefinition.StorageUnit
    let samples =
        projection.Column.Values
        |> Seq.map (fun x -> UnitBindings.inExact UnitBindings.minutes (DecimalQuantity(x, unit)))
        |> Seq.toArray
    if samples.Length = 0 then None else Some (Measured.meanDecimal samples)

let selected = project [| "a"; "b"; "c" |]
if meanMinutes selected <> Some 1M<minute> || meanMinutes (project [| "b" |]) <> None then
    failwith "Check the denominator."
if Seq.toList selected.Column.SourceIndices <> [0; 2] ||
   selected.Report.Rows[1].MissingReason.Value <> MissingReason.Declined then
    failwith "The projection lost a source position or reason."
```

The mean of the two present attempts is one minute. Selecting only the child who
declined gives `None`. A present, zero-length practice session would contribute zero
and increase the denominator. These data have one attempt per child. With repeated
attempts, decide how to weight them before projecting.

## Summarize ordered ratings

Reference `Indelvi.Observations.Numerics`. Clarity has ordered categories. Its storage
codes can be counted and ranked without treating the gaps as measured distances.

```fsharp
open System
open Axiotypic.Measurements
open Axiotypic.Measurements.Numerics
open Indelvi.Observations
open Indelvi.Observations.Numerics
open Axiotypic.Observations

let clarity =
    Measure<SpeechClarity>(Uri "https://example.org/measures/clarity",
                           MeasurementLevel.Ordinal, "Clarity", "How clear was the word?")
let binding = MeasureBinding.SpeechClarity(clarity, DefinitionId("speech.clarity", 1), "speech")
let catalog = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding)
let handle = catalog.Resolve<SpeechClarity, byte>(clarity.Id)
let variable = handle.Variable
let attempt key = ObservationContext("a", key, sourceKey = "clinic", procedureKey = "speech")
let batch =
    ObservationBatch.Create(variable,
        [| Observation.RecordStored(variable, attempt "1", SpeechClarity.Unclear.GetCategory())
           Observation.Missing(variable, attempt "2", MissingReason.Declined)
           Observation.RecordStored(variable, attempt "3", SpeechClarity.Clear.GetCategory()) |])
let selection = AssessmentSelection("speech", [| "a" |], fun _ -> true)
let cohort = AssessmentCohort.Select(handle, batch, selection)
let column = cohort.Project("clarity", MissingPolicy.Omit).Column
let found, median = column.TryQuantile(0.5)

if column.CategoryCounts() <> [| 1; 0; 1 |] || not found || median <> SpeechClarity.Unclear.GetCategory() then
    failwith "Expected an unused middle category and the lower median."
```

Developing has a count of zero. The declined response belongs in the report.
`MissingPolicy.Preserve` would need a valid placeholder, and zero is outside this
codebook. For Never in a frequency assessment, zero is a valid answer and the
presence mask distinguishes it from a placeholder.

For more examples, see the [F# binding and exchange tests](../observations/test/Indelvi.Observations.FSharp.Tests/BindingTests.fs)
and [F# analysis tests](../observations/test/Indelvi.Observations.FSharp.Tests/NumericsTests.fs).
The [API guide](observations.md#analysis-belongs-to-the-protocol) covers alignment,
coverage and aggregation.

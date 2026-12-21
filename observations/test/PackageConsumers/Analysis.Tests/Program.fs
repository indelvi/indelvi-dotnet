// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

open System
open Microsoft.FSharp.Data.UnitSystems.SI.UnitSymbols
open Axiotypic.Measurements
open Axiotypic.Measurements.Numerics
open Axiotypic.Numerics.FSharp
open Axiotypic.Values.FSharp
open Axiotypic.Values.Units
open Indelvi.Observations
open Indelvi.Observations.Numerics

let measure =
    Measure<Amount>(Uri "https://example.org/practice-v1", MeasurementLevel.Ratio,
                    "Practice", "Duration", unit = "min", isExtensive = true)

let binding = MeasureBinding.Duration(measure, DefinitionId("duration", 1), "timer", 240M)
let catalogue = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding)
let handle = catalogue.Resolve<Amount, decimal>(measure.Id)

let record (elapsed: decimal<s>) =
    let quantity = UnitBindings.ofDecimal UnitBindings.seconds elapsed
    AssessmentRecording.RecordQuantity(handle, quantity, TimeProvider.System)

let scope = ExchangeScope("child", "device")
let first = record 90M<s>
let batch = ObservationExchange.ExportBatch(handle, [| first; first; record 30M<s> |], fun _ -> scope)
let selection = AssessmentSelection("timer", [| "child" |], fun _ -> true)
let cohort = AssessmentCohort.Select(handle, batch, selection)
let column = cohort.Project("practice", MissingPolicy.Omit).Column
let storage = nonNull column.SourceDefinition.StorageUnit

let samples: decimal<minute> array =
    column.Values
    |> Seq.map (fun value -> UnitBindings.inExact UnitBindings.minutes (DecimalQuantity(value, storage)))
    |> Seq.toArray

if Seq.toList column.SourceIndices <> [0; 2] || Measured.meanDecimal samples <> 1M<minute> then
    failwith "Expected one minute across two distinct attempts."

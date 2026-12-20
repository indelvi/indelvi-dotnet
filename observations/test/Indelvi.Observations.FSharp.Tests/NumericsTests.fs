// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

module Indelvi.Observations.FSharp.Tests.NumericsTests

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
open Xunit

let private practice =
    Measure<Amount>(Uri "https://example.org/practice", MeasurementLevel.Ratio,
                    "Practice", "How long?", unit = "min", isExtensive = true)

let private handle =
    let binding =
        MeasureBinding.Duration(practice, DefinitionId("practice", 1), "timer", 240M)
            .WithAggregation(AggregationRule.DisjointDurations("session-v1"))
    let catalogue = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding)
    catalogue.Resolve<Amount, decimal>(practice.Id)

let private context child record =
    ObservationContext(child, record, sourceKey = "device", procedureKey = "timer")

let private timed child record (elapsed: decimal<s>) =
    let input = UnitBindings.ofDecimal UnitBindings.seconds elapsed
    Observation.RecordQuantity(handle.Variable, context child record, input)

let private meanMinutes (cohort: AssessmentCohort<decimal>) =
    let column = cohort.Project("practice", MissingPolicy.Omit).Column
    let storage = nonNull column.SourceDefinition.StorageUnit
    let samples: decimal<minute> array =
        column.Values
        |> Seq.map (fun x -> UnitBindings.inExact UnitBindings.minutes (DecimalQuantity(x, storage)))
        |> Seq.toArray
    if samples.Length = 0 then None else Some (Measured.meanDecimal samples)

[<Fact>]
let ``a measured mean retains the source positions and omits declined answers`` () =
    let rows =
        [| timed "a" "1" 90M<s>
           Observation.Missing(handle.Variable, context "b" "2", MissingReason.Declined)
           timed "c" "3" 30M<s> |]
    let batch = ObservationBatch.Create(handle.Variable, rows)
    let select cases =
        AssessmentCohort.Select(handle, batch, AssessmentSelection("timer", cases, fun _ -> true))
    let cohort = select [| "a"; "b"; "c" |]
    let projection = cohort.Project("practice", MissingPolicy.Omit)
    Assert.Equal(Some 1M<minute>, meanMinutes cohort)
    Assert.Equal(None, meanMinutes (select [| "b" |]))
    Assert.Equal<int list>([0; 2], Seq.toList projection.Column.SourceIndices)
    Assert.Equal(MissingReason.Declined, projection.Report.Rows[1].MissingReason.Value)
    let approximate = cohort.ProjectDouble("approximate", MissingPolicy.Omit)
    Assert.Equal(ProjectionPrecision.Approximate, approximate.Column.Precision)
    Assert.Equal(1.5M, approximate.Exact.Column.Values[0])

[<Fact>]
let ``adjacent practice sessions sum in the registered unit`` () =
    let batch = ObservationBatch.Create(handle.Variable, [| timed "a" "1" 90M<s>; timed "a" "2" 30M<s> |])
    let cohort = AssessmentCohort.Select(handle, batch, AssessmentSelection("timer", [| "a" |], fun _ -> true))
    let start = DateTimeOffset.FromUnixTimeSeconds(1800000000L)
    let interval a b = EffectiveTime.During(start.AddSeconds(a), start.AddSeconds(b))
    let coverage =
        DurationCoverage("session-v1", interval 0.0 120.0,
                         fun _ key -> if key = "1" then interval 0.0 90.0 else interval 90.0 120.0)
    let summary = AssessmentSummary.TotalDuration(cohort, coverage)
    let total: decimal<s> = UnitBindings.inExact UnitBindings.seconds summary.Total
    Assert.Equal(120M<s>, total)
    Assert.Equal(CoverageStatus.Complete, summary.Coverage)

[<Fact>]
let ``ordinal answers retain unused levels and the lower median`` () =
    let clarity =
        Measure<SpeechClarity>(Uri "https://example.org/clarity", MeasurementLevel.Ordinal,
                               "Clarity", "How clear was the word?")
    let binding = MeasureBinding.SpeechClarity(clarity, DefinitionId("clarity", 1), "speech")
    let catalogue = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding)
    let registered = catalogue.Resolve<SpeechClarity, byte>(clarity.Id)
    let variable = registered.Variable
    let attempt key = ObservationContext("a", key, sourceKey = "clinic", procedureKey = "speech")
    let batch =
        ObservationBatch.Create(variable,
            [| Observation.RecordStored(variable, attempt "first", 10uy)
               Observation.Missing(variable, attempt "second", MissingReason.Declined)
               Observation.RecordStored(variable, attempt "third", 90uy) |])
    let cohort = AssessmentCohort.Select(registered, batch, AssessmentSelection("speech", [| "a" |], fun _ -> true))
    let column = cohort.Project("clarity", MissingPolicy.Omit).Column
    let keys = column.SourceDefinition.DescribeDomain().Categories |> Seq.map (fun category -> category.Key)
    Assert.Equal<string list>(["unclear"; "developing"; "clear"], Seq.toList keys)
    Assert.Equal<int list>([1; 0; 1], column.CategoryCounts() |> Array.toList)
    Assert.Equal(1, column.Exclusions[0].SourceIndex)
    let ok, median = column.TryQuantile(0.5)
    Assert.True(ok)
    Assert.Equal(10uy, median)
    let error =
        Assert.Throws<ProjectionException>(fun () ->
            cohort.Project("clarity", MissingPolicy.Preserve) |> ignore)
    Assert.Equal(1, error.SourceIndex)

[<Fact>]
let ``preserved Never has a valid zero code and a declined answer has no value`` () =
    let measure =
        Measure<BehaviorFrequency>(Uri "https://example.org/frequency", MeasurementLevel.Ordinal,
                                   "Frequency", "How often?")
    let binding = MeasureBinding.BehaviorFrequency(measure, DefinitionId("frequency", 1), "parent")
    let catalogue = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding)
    let registered = catalogue.Resolve<BehaviorFrequency, byte>(measure.Id)
    let variable = registered.Variable
    let batch =
        ObservationBatch.Create(variable,
            [| Observation.RecordStored(variable, ObservationContext("a", procedureKey = "parent"),
                                        BehaviorFrequency.Never.GetCategory())
               Observation.Missing(variable, ObservationContext("b", procedureKey = "parent"), MissingReason.Declined) |])
    let selection = AssessmentSelection("parent", [| "a"; "b" |], fun _ -> true)
    let column = AssessmentCohort.Select(registered, batch, selection).Project("frequency", MissingPolicy.Preserve).Column
    Assert.Equal(0uy, column.Values[0])
    let valid = nonNull column.Present
    Assert.True(valid[0])
    Assert.False(valid[1])
    Assert.Equal<int list>([1; 0; 0; 0], column.CategoryCounts() |> Array.toList)

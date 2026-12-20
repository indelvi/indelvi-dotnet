// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

module Indelvi.Observations.FSharp.Tests.BindingTests

open System
open System.IO
open Microsoft.FSharp.Data.UnitSystems.SI.UnitSymbols
open Axiotypic.Measurements
open Axiotypic.Values.FSharp
open Axiotypic.Values.Units
open Indelvi.Observations
open Xunit

open Axiotypic.Observations

let private practice =
    Measure<Amount>(Uri "https://example.org/measures/practice-v1", MeasurementLevel.Ratio,
                    "Practice", "Time spent practising independently.", unit = "min", isExtensive = true)

let private binding =
    MeasureBinding.Duration(practice, DefinitionId("practice.duration", 1), "independent-practice-v1", 240M)

let private measures = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding)
let private handle = measures.Resolve<Amount, decimal>(practice.Id)
let private scope = ExchangeScope("child-7", "timer-1")
let private timer (seconds: decimal<s>) = UnitBindings.ofDecimal UnitBindings.seconds seconds

[<Fact>]
let ``measured seconds round trip through compact minutes and a shared batch`` () =
    let local = AssessmentRecording.RecordQuantity(handle, timer 90M<s>, TimeProvider.System)
    let shared = ObservationExchange.Export(handle, local, scope)
    let batch = Axiotypic.Observations.ObservationBatch.Create(handle.Variable, [| shared |])
    use stream = new MemoryStream()
    ObservationJson.WriteBatch(stream, batch)
    stream.Position <- 0L
    let limits = Axiotypic.Observations.ObservationJsonLimits(65536, 16, 1)
    let copy = ObservationJson.ReadBatch<decimal>(stream, measures.Variables, limits)
    let restored = ObservationExchange.Import(handle, copy[0], scope)
    let quantity = DecimalQuantity(restored.Local.Value.GetAmount(), nonNull handle.Variable.StorageUnit)
    let seconds: decimal<s> = UnitBindings.inExact UnitBindings.seconds quantity
    Assert.Equal(1.5M, shared.Value)
    Assert.Equal(90M<s>, seconds)
    Assert.Equal(local, restored.Local)
    Assert.Same(copy[0], ObservationExchange.Export(handle, restored))

[<Fact>]
let ``conversion failures preserve their cause and return no local row`` () =
    let ok, row, error = AssessmentRecording.TryRecordQuantity(handle, timer 1M<s>, TimeProvider.System)
    Assert.False(ok)
    Assert.Null(row)
    Assert.Equal(ConversionError.Inexact, (nonNull error).ConversionError.Value)

[<Struct>]
type WordId =
    { Id: uint64 }
    interface IObservationParameter with
        member _.ParameterType = MeasurementParameterType.Integer
        member x.GetIntegerId() = x.Id
        member _.GetTextId() = ReadOnlySpan<char>(IObservationParameter.ThrowParameterMismatchException<char[]>())

[<Fact>]
let ``a word target is independent of case and clarity code`` () =
    let clarity =
        Measure<SpeechClarity, WordId>(Uri "https://example.org/measures/clarity",
                                       MeasurementLevel.Ordinal, "Clarity", "How clear was the word?")
    let shapes =
        ObservationShapeRegistry.Default.WithShapes(
            [| ObservationShape.Create<SpeechClarity, WordId>(MeasureType.SpeechClarityWord) |])
    let target = TargetCodec.Integer<WordId>("word-v1", fun id -> { Id = id })
    let rating = MeasureBinding.SpeechClarity(clarity, DefinitionId("speech.clarity", 1), "single-word-v1", target)
    let catalogue = MeasureCatalogue.Create(shapes, rating)
    let registered = catalogue.Resolve<SpeechClarity, WordId, byte>(clarity.Id)
    let local = clarity.CreateObservation({ Id = 17UL }, SpeechClarity.Clear)
    let shared = ObservationExchange.Export(registered, local, scope)
    let restored = ObservationExchange.Import(registered, shared, scope)
    Assert.Equal("word-v1:17", shared.Context.TargetKey)
    Assert.Equal(90uy, shared.Value)
    Assert.Equal(17UL, restored.Local.Parameter.Id)
    Assert.Equal(local.Id, restored.Local.Id)

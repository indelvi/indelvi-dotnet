// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Microsoft.Extensions.Time.Testing;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

public sealed class ObservationExchangeTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 11, 12, 13, TimeSpan.Zero);
    private static readonly ExchangeScope Scope = new("child-7", "timer-1");
    private static readonly Measure<Amount> Practice = new(new Uri("https://example.org/practice-v1"),
        MeasurementLevel.Ratio, "Practice", "Duration", unit: "min", isExtensive: true);
    private static readonly RegisteredMeasure<Amount, decimal> Duration =
        MeasureCatalogue.Create(ObservationShapeRegistry.Default,
            MeasureBinding.Duration(Practice, new DefinitionId("duration", 1), "independent", 240m))
        .Resolve<Amount, decimal>(Practice.Id);

    [Fact]
    public void PreviousCompactDurationSurvivesExchangeByteForByte()
    {
        const string json = """{"d":2010,"i":42,"t":1733011200000,"r":1733011200200,"m":540188546050,"v":1.5}""";
        var local = Assert.IsType<Observation<Amount>>(JsonSerializer.Deserialize<Observation>(json));
        var shared = ObservationExchange.Export(Duration, local, Scope);
        Assert.Equal("42", shared.Context.RecordKey);
        var restored = ObservationExchange.Import(Duration, shared, Scope);
        Assert.Equal(json, JsonSerializer.Serialize<Observation>(restored.Local));
        Assert.Equal(json, JsonSerializer.Serialize(restored.Local, typeof(Observation), JsonContext.Default));
    }

    [Fact]
    public void LiveRecordingReportsAnInvalidClockWithoutCreatingAnAnswer()
    {
        var quantity = new DecimalQuantity(90m, KnownUnits.Second);
        var clock = new FakeTimeProvider(Observation.MinimumObservationTime.AddMilliseconds(-1));
        Assert.False(AssessmentRecording.TryRecordQuantity(Duration, quantity, clock, out var row, out var issue));
        Assert.Null(row);
        Assert.Equal("UnrepresentableTime", issue.Code);
        Assert.Equal("observedAt", issue.Path);
        Assert.Throws<ArgumentNullException>(() =>
            AssessmentRecording.TryRecordQuantity(Duration, quantity, null!, out _, out _));

        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(AssessmentRecording.TryRecordQuantity(Duration, quantity, clock, out row, out issue));
        Assert.Null(issue);
        Assert.Equal(Observation.MinimumObservationTime, row.Time);
        Assert.Null(row.Recorded);
    }

    [Fact]
    public void HistoricalRecordingRejectsTimesOutsideTheLiveWindow()
    {
        var input = new DecimalQuantity(90m, KnownUnits.Second);
        var clock = new FakeTimeProvider(Now);
        DateTimeOffset[] times = [Observation.MinimumObservationTime.AddMilliseconds(-1), Now.AddMinutes(2)];
        foreach (var time in times)
        {
            Assert.False(AssessmentRecording.TryRecordQuantity(Duration, input, time, clock, out var result, out var issue));
            Assert.Null(result);
            Assert.Equal("UnrepresentableTime", issue.Code);
        }
    }

    [Fact]
    public void QuantityConvertsExactlyOnceAndPreservesCompactJson()
    {
        var local = AssessmentRecording.RecordQuantity(Duration,
            new DecimalQuantity(90m, KnownUnits.Second), Now.AddDays(-1), new FakeTimeProvider(Now));
        Assert.Equal(1.5m, local.Value.GetAmount());
        Assert.Equal(Now.AddDays(-1), local.Time);
        Assert.Equal(Now, local.Recorded);
        var shared = ObservationExchange.Export(Duration, local, Scope);
        Assert.Equal(1.5m, shared.Value);
        Assert.Same(KnownUnits.Minute, shared.Definition.StorageUnit);
        Assert.Equal(Now, shared.Context.RecordedAt);
        Assert.Null(shared.Context.TargetKey);
        var restored = ObservationExchange.Import(Duration, shared, Scope);
        Assert.Equal(local.Id, restored.Local.Id);
        Assert.Equal(local.Time, restored.Local.Time);
        Assert.Equal(local.Recorded, restored.Local.Recorded);
        Assert.Equal(local.Value, restored.Local.Value);
        var compact = JsonSerializer.Serialize<Observation>(local);
        Assert.DoesNotContain("unit", compact, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Scope.CaseKey, compact, StringComparison.Ordinal);
        Assert.Equal(compact, JsonSerializer.Serialize<Observation>(restored.Local));
        AssertJson.Roundtrip<Observation>(restored.Local, JsonContext.Default);
    }

    [Fact]
    public void ConversionAndDomainFailuresAreDistinct()
    {
        var clock = new FakeTimeProvider(Now);
        var allowed = AssessmentRecording.RecordQuantity(Duration, new DecimalQuantity(300m, KnownUnits.Second), clock);
        Assert.Equal(5m, allowed.Value.GetAmount());
        Assert.Null(allowed.Recorded);
        Assert.False(AssessmentRecording.TryRecordQuantity(Duration, new DecimalQuantity(14460m, KnownUnits.Second),
            clock, out var row, out var issue));
        Assert.Null(row);
        Assert.Equal("OutOfDomain", issue.Code);
        Assert.Equal(Duration.Variable.Id, issue.Validation!.DefinitionId);
        Assert.False(AssessmentRecording.TryRecordQuantity(Duration, new DecimalQuantity(1m, KnownUnits.Second),
            clock, out _, out issue));
        Assert.Equal(ConversionError.Inexact, issue.ConversionError);
        Assert.False(AssessmentRecording.TryRecordQuantity(Duration, new DecimalQuantity(1m, KnownUnits.Kilogram),
            clock, out _, out issue));
        Assert.Equal(ConversionError.WrongKind, issue.ConversionError);
        var unbound = Practice.CreateObservation(new Amount(241m), clock);
        Assert.False(ObservationExchange.TryExport(Duration, unbound, Scope, out _, out issue));
        Assert.Equal("OutOfDomain", issue.Code);
    }

    [Fact]
    public void ALocalAnswerCannotBeExportedWithAnotherMeasuresRegistration()
    {
        var other = new Measure<Amount>(new Uri("https://example.org/homework-v1"), MeasurementLevel.Ratio,
            "Homework", "Duration", unit: "min");
        var local = other.CreateObservation(new Amount(1.5m), new FakeTimeProvider(Now));
        Assert.False(ObservationExchange.TryExport(Duration, local, Scope, out var result, out var issue));
        Assert.Null(result);
        Assert.Equal("MeasureMismatch", issue.Code);
    }

    [Fact]
    public void OriginalOffsetsAndResultAvailabilitySurviveReexport()
    {
        var instant = Now.ToOffset(TimeSpan.FromHours(2));
        var context = new Shared.ObservationContext(Scope.CaseKey, "42", Shared.EffectiveTime.At(instant),
            Scope.SourceKey, procedureKey: Duration.ProcedureKey, resultAt: instant.AddSeconds(5),
            recordedAt: instant.AddSeconds(-60));
        var shared = Shared.Observation.RecordStored(Duration.Variable, context, 12.50m);
        var restored = ObservationExchange.Import(Duration, shared, Scope);
        Assert.Equal(ObservationId.FromInt64(42), restored.Local.Id);
        Assert.Equal(TimeSpan.Zero, restored.Local.Time.Offset);
        Assert.Equal(Now, restored.Local.Time);
        Assert.Equal(Now.AddSeconds(-60), restored.Local.Recorded);

        var original = ObservationExchange.Export(Duration, restored);
        Assert.Same(shared, original);
        Assert.Equal(instant.Offset, original.Context.Effective!.Start.Offset);
        Assert.Equal(instant.AddSeconds(5), original.Context.ResultAt);
        var second = MeasureCatalogue.Create(ObservationShapeRegistry.Default,
            MeasureBinding.Duration(Practice, Duration.Variable, "prompted")).Resolve<Amount, decimal>(Practice.Id);
        Assert.Throws<ArgumentException>(() => ObservationExchange.Export(second, restored));
    }

    [Theory]
    [InlineData("case", "ScopeMismatch")]
    [InlineData("source", "ScopeMismatch")]
    [InlineData("procedure", "ProcedureMismatch")]
    [InlineData("target", "InvalidTarget")]
    [InlineData("revision", "DefinitionConflict")]
    [InlineData("unit", "DefinitionConflict")]
    [InlineData("missing", "MissingResult")]
    [InlineData("null", "InvalidRecordKey")]
    [InlineData("padding", "InvalidRecordKey")]
    [InlineData("zero", "InvalidRecordKey")]
    [InlineData("large", "InvalidRecordKey")]
    [InlineData("interval", "UnrepresentableTime")]
    [InlineData("unknown", "UnrepresentableTime")]
    [InlineData("early", "UnrepresentableTime")]
    [InlineData("future", "UnrepresentableTime")]
    [InlineData("observedTicks", "UnrepresentableTime")]
    [InlineData("recordedTicks", "UnrepresentableTime")]
    public void FailedImportDoesNotCreateAnObservation(string change, string expected)
    {
        var definition = change switch
        {
            "revision" => Variable.Quantity(new DefinitionId("duration", 2), MeasurementScale.Ratio,
                KnownUnits.Minute, new NumericDomain<decimal>(0, 240)),
            "unit" => Variable.Quantity(Duration.Variable.Id, MeasurementScale.Ratio,
                KnownUnits.Second, new NumericDomain<decimal>(0, 240)),
            _ => Duration.Variable,
        };
        var context = new Shared.ObservationContext(
            change == "case" ? "wrong" : Scope.CaseKey,
            change switch { "null" => null, "padding" => "01", "zero" => "0", "large" => "9007199254740992", _ => "1" },
            change switch
            {
                "interval" => Shared.EffectiveTime.During(Now, Now.AddMinutes(1)),
                "unknown" => null,
                "early" => Shared.EffectiveTime.At(Observation.MinimumObservationTime.AddMilliseconds(-1)),
                "observedTicks" => Shared.EffectiveTime.At(Now.AddTicks(1)),
                _ => Shared.EffectiveTime.At(Now),
            },
            change == "source" ? "wrong" : Scope.SourceKey,
            change == "target" ? "word:1" : null,
            change == "procedure" ? "wrong" : Duration.ProcedureKey,
            recordedAt: change switch
            {
                "future" => Now.AddMilliseconds(-60001),
                "recordedTicks" => Now.AddTicks(1),
                _ => null,
            });
        var shared = change == "missing"
            ? Shared.Observation.Missing(definition, context, Shared.MissingReason.Declined)
            : Shared.Observation.RecordStored(definition, context, 0m);

        Assert.False(ObservationExchange.TryImport(Duration, shared, Scope, out var result, out var issue));
        Assert.Null(result);
        Assert.Equal(expected, issue.Code);
        Assert.DoesNotContain(Scope.CaseKey, issue.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => ObservationExchange.Import(Duration, shared, Scope));
    }

    [Fact]
    public void RatingsBinariesAndCountsRoundTripIncludingZeroAndTheLargestCount()
    {
        Verify(MeasurementLevel.Ordinal, SpeechClarity.Clear, (byte)90, MeasureBinding.SpeechClarity);
        Verify(MeasurementLevel.Ordinal, Completeness.Partial, (byte)10, MeasureBinding.Completeness);
        Verify(MeasurementLevel.Ordinal, BehaviorFrequency.Never, (byte)0, MeasureBinding.BehaviorFrequency);
        Verify(MeasurementLevel.Nominal, Binary.False, false, MeasureBinding.Binary);
        Verify(MeasurementLevel.Absolute, new Count(Count.MaxValue), Count.MaxValue, MeasureBinding.AbsoluteCount);

        static void Verify<TValue, TStored>(MeasurementLevel level, TValue value, TStored stored,
            Func<Measure<TValue>, DefinitionId, string, IMeasureBinding> bind)
            where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
        {
            var measure = new Measure<TValue>(new Uri("https://example.org/answer"), level, "Answer", "Question");
            var catalogue = MeasureCatalogue.Create(ObservationShapeRegistry.Default,
                bind(measure, new DefinitionId("answer", 1), "protocol"));
            var handle = catalogue.Resolve<TValue, TStored>(measure.Id);
            var local = measure.CreateObservation(value, new FakeTimeProvider(Now));
            var shared = ObservationExchange.Export(handle, local, Scope);
            Assert.True(shared.HasValue);
            Assert.Equal(stored, shared.Value);
            var restored = ObservationExchange.Import(handle, shared, Scope);
            Assert.Equal(local, restored.Local);
            Assert.Equal(value, restored.Local.Value);
            Assert.Null(restored.Local.Recorded);
        }
    }

    [Fact]
    public void ATargetThatTheDecoderRejectsIsInvalid()
    {
        var word = new Measure<SpeechClarity, TestParameter>(new Uri("https://example.org/word"),
            MeasurementLevel.Ordinal, "Clarity", "Clear?");
        var shapes = ObservationShapeRegistry.Default.WithShapes(
            [ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.SpeechClarityWord)]);
        Exception[] rejections = [new ArgumentException(), new FormatException(), new OverflowException(), new ParameterTypeMismatchException()];
        foreach (var rejection in rejections)
        {
            var handle = MeasureCatalogue.Create(shapes, MeasureBinding.SpeechClarity(word, new DefinitionId("word", 1),
                "single", TargetCodec.Integer<TestParameter>("word-v1", _ => throw rejection)))
                .Resolve<SpeechClarity, TestParameter, byte>(word.Id);
            var shared = Shared.Observation.RecordStored(handle.Variable, new Shared.ObservationContext(
                Scope.CaseKey, "42", Shared.EffectiveTime.At(Now), Scope.SourceKey, "word-v1:17", "single"), (byte)90);

            Assert.False(ObservationExchange.TryImport(handle, shared, Scope, out _, out var issue));
            Assert.Equal("InvalidTarget", issue.Code);
        }
    }

    [Fact]
    public void TargetedAnswersRequireTheRightSchemeAndKeepRepeatedAttempts()
    {
        var word = new Measure<SpeechClarity, TestParameter>(new Uri("https://example.org/word"),
            MeasurementLevel.Ordinal, "Clarity", "Clear?");
        var shapes = ObservationShapeRegistry.Default.WithShapes(
            [ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.SpeechClarityWord)]);
        var catalogue = MeasureCatalogue.Create(shapes, MeasureBinding.SpeechClarity(word,
            new DefinitionId("word", 1), "single", TargetCodec.Integer("word-v1", id => new TestParameter(id))));
        var handle = catalogue.Resolve<SpeechClarity, TestParameter, byte>(word.Id);
        var clock = new FakeTimeProvider(Now);
        var first = word.CreateObservation(new TestParameter(17), SpeechClarity.Unclear, clock);
        var second = word.CreateObservation(new TestParameter(17), SpeechClarity.Clear, clock);
        foreach (var local in new[] { first, second })
        {
            var exported = ObservationExchange.Export(handle, local, Scope);
            Assert.Equal("word-v1:17", exported.Context.TargetKey);
            var imported = ObservationExchange.Import(handle, exported, Scope);
            Assert.Equal(local.Id, imported.Local.Id);
            Assert.Equal(local.Parameter, imported.Local.Parameter);
            Assert.Equal(local.Value, imported.Local.Value);
            Assert.Same(exported, ObservationExchange.Export(handle, imported));
        }

        var bad = Shared.Observation.RecordStored(handle.Variable, new Shared.ObservationContext(
            Scope.CaseKey, "42", Shared.EffectiveTime.At(Now), Scope.SourceKey, "item:17", "single"), (byte)90);
        Assert.False(ObservationExchange.TryImport(handle, bad, Scope, out _, out var issue));
        Assert.Equal("InvalidTarget", issue.Code);
    }
}

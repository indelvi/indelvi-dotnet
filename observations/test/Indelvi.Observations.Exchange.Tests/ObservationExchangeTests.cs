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
    private static readonly DateTimeOffset s_now = new(2026, 1, 10, 11, 12, 13, TimeSpan.Zero);
    private static readonly ExchangeScope s_scope = new("child-7", "timer-1");
    private static readonly Measure<Amount> s_practice = new(new Uri("https://example.org/practice-v1"),
        MeasurementLevel.Ratio, "Practice", "Duration", unit: "min", isExtensive: true);
    private static readonly RegisteredMeasure<Amount, decimal> s_duration =
        MeasureCatalog.Create(ObservationShapeRegistry.Default,
            MeasureBinding.Duration(s_practice, new DefinitionId("duration", 1), "independent", 240m))
        .Resolve<Amount, decimal>(s_practice.Id);

    [Fact]
    public void PreviousCompactDurationSurvivesExchangeByteForByte()
    {
        const string json = """{"d":2010,"i":42,"t":1733011200000,"r":1733011200200,"m":540188546050,"v":1.5}""";
        var local = Assert.IsType<Observation<Amount>>(JsonSerializer.Deserialize<Observation>(json));
        var shared = ObservationExchange.Export(s_duration, local, s_scope);
        Assert.Equal("42", shared.Context.RecordKey);
        var restored = ObservationExchange.Import(s_duration, shared, s_scope);
        Assert.Equal(json, JsonSerializer.Serialize<Observation>(restored.Local));
        Assert.Equal(json, JsonSerializer.Serialize(restored.Local, typeof(Observation), JsonContext.Default));
    }

    [Fact]
    public void LiveRecordingReportsAnInvalidClockWithoutCreatingAnAnswer()
    {
        var quantity = new DecimalQuantity(90m, KnownUnits.Second);
        var clock = new FakeTimeProvider(Observation.MinimumObservationTime.AddMilliseconds(-1));
        Assert.False(AssessmentRecording.TryRecordQuantity(s_duration, quantity, clock, out var row, out var issue));
        Assert.Null(row);
        Assert.Equal(AssessmentIssueCodes.UnrepresentableTime, issue.Code);
        Assert.Equal("observedAt", issue.Path);
        _ = Assert.Throws<ArgumentNullException>(() =>
            AssessmentRecording.TryRecordQuantity(s_duration, quantity, null!, out _, out _));

        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(AssessmentRecording.TryRecordQuantity(s_duration, quantity, clock, out row, out issue));
        Assert.Null(issue);
        Assert.Equal(Observation.MinimumObservationTime, row.Time);
        Assert.Null(row.Recorded);
    }

    [Fact]
    public void HistoricalRecordingRejectsTimesOutsideTheLiveWindow()
    {
        var input = new DecimalQuantity(90m, KnownUnits.Second);
        var clock = new FakeTimeProvider(s_now);
        DateTimeOffset[] times = [Observation.MinimumObservationTime.AddMilliseconds(-1), s_now.AddMinutes(2)];
        foreach (var time in times)
        {
            Assert.False(AssessmentRecording.TryRecordQuantity(s_duration, input, time, clock, out var result, out var issue));
            Assert.Null(result);
            Assert.Equal(AssessmentIssueCodes.UnrepresentableTime, issue.Code);
        }
    }

    [Fact]
    public void QuantityConvertsExactlyOnceAndPreservesCompactJson()
    {
        var local = AssessmentRecording.RecordQuantity(s_duration,
            new DecimalQuantity(90m, KnownUnits.Second), s_now.AddDays(-1), new FakeTimeProvider(s_now));
        Assert.Equal(1.5m, local.Value.GetAmount());
        Assert.Equal(s_now.AddDays(-1), local.Time);
        Assert.Equal(s_now, local.Recorded);
        var shared = ObservationExchange.Export(s_duration, local, s_scope);
        Assert.Equal(1.5m, shared.Value);
        Assert.Same(KnownUnits.Minute, shared.Definition.StorageUnit);
        Assert.Equal(s_now, shared.Context.RecordedAt);
        Assert.Null(shared.Context.TargetKey);
        var restored = ObservationExchange.Import(s_duration, shared, s_scope);
        Assert.Equal(local.Id, restored.Local.Id);
        Assert.Equal(local.Time, restored.Local.Time);
        Assert.Equal(local.Recorded, restored.Local.Recorded);
        Assert.Equal(local.Value, restored.Local.Value);
        var compact = JsonSerializer.Serialize<Observation>(local);
        Assert.DoesNotContain("unit", compact, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(s_scope.CaseKey, compact, StringComparison.Ordinal);
        Assert.Equal(compact, JsonSerializer.Serialize<Observation>(restored.Local));
        AssertJson.Roundtrip<Observation>(restored.Local, JsonContext.Default);
    }

    [Fact]
    public void ConversionAndDomainFailuresAreDistinct()
    {
        var clock = new FakeTimeProvider(s_now);
        var allowed = AssessmentRecording.RecordQuantity(s_duration, new DecimalQuantity(300m, KnownUnits.Second), clock);
        Assert.Equal(5m, allowed.Value.GetAmount());
        Assert.Null(allowed.Recorded);
        Assert.False(AssessmentRecording.TryRecordQuantity(s_duration, new DecimalQuantity(14460m, KnownUnits.Second),
            clock, out var row, out var issue));
        Assert.Null(row);
        Assert.Equal("OutOfDomain", issue.Code);
        Assert.Equal(s_duration.Variable.Id, issue.Validation!.DefinitionId);
        Assert.False(AssessmentRecording.TryRecordQuantity(s_duration, new DecimalQuantity(1m, KnownUnits.Second),
            clock, out _, out issue));
        Assert.Equal(ConversionError.Inexact, issue.ConversionError);
        Assert.False(AssessmentRecording.TryRecordQuantity(s_duration, new DecimalQuantity(1m, KnownUnits.Kilogram),
            clock, out _, out issue));
        Assert.Equal(ConversionError.WrongKind, issue.ConversionError);
        var unbound = s_practice.CreateObservation(new Amount(241m), clock);
        Assert.False(ObservationExchange.TryExport(s_duration, unbound, s_scope, out _, out issue));
        Assert.Equal("OutOfDomain", issue.Code);
    }

    [Fact]
    public void ThrowingMethodsCarryTheIssueThatTryReports()
    {
        var clock = new FakeTimeProvider(s_now);
        var inexact = Assert.Throws<AssessmentIssueException>(() =>
            AssessmentRecording.RecordQuantity(s_duration, new DecimalQuantity(1m, KnownUnits.Second), clock));
        Assert.Equal(AssessmentIssueCodes.ConversionFailed, inexact.Issue.Code);
        Assert.Equal("value", inexact.Issue.Path);
        Assert.Equal(ConversionError.Inexact, inexact.Issue.ConversionError);
        Assert.Equal(inexact.Issue.Message, inexact.Message);
        Assert.Null(inexact.ParamName);
        _ = Assert.IsAssignableFrom<ArgumentException>(inexact);

        var late = Assert.Throws<AssessmentIssueException>(() => AssessmentRecording.RecordQuantity(s_duration,
            new DecimalQuantity(90m, KnownUnits.Second), s_now.AddMinutes(2), clock));
        Assert.Equal(AssessmentIssueCodes.UnrepresentableTime, late.Issue.Code);
        Assert.Equal("observedAt", late.Issue.Path);

        // A code from Axiotypic's validation keeps the original issue.
        var unbound = s_practice.CreateObservation(new Amount(241m), clock);
        var outOfDomain = Assert.Throws<AssessmentIssueException>(() => ObservationExchange.Export(s_duration, unbound, s_scope));
        Assert.Equal("OutOfDomain", outOfDomain.Issue.Code);
        Assert.Equal(s_duration.Variable.Id, outOfDomain.Issue.Validation!.DefinitionId);

        _ = Assert.Throws<ArgumentNullException>("issue", () => new AssessmentIssueException(null!));
    }

    [Fact]
    public void ALocalAnswerCannotBeExportedWithAnotherMeasuresRegistration()
    {
        var other = new Measure<Amount>(new Uri("https://example.org/homework-v1"), MeasurementLevel.Ratio,
            "Homework", "Duration", unit: "min");
        var local = other.CreateObservation(new Amount(1.5m), new FakeTimeProvider(s_now));
        Assert.False(ObservationExchange.TryExport(s_duration, local, s_scope, out var result, out var issue));
        Assert.Null(result);
        Assert.Equal(AssessmentIssueCodes.MeasureMismatch, issue.Code);
    }

    [Fact]
    public void OriginalOffsetsAndResultAvailabilitySurviveReexport()
    {
        var instant = s_now.ToOffset(TimeSpan.FromHours(2));
        var context = new Shared.ObservationContext(s_scope.CaseKey, "42", Shared.EffectiveTime.At(instant),
            s_scope.SourceKey, procedureKey: s_duration.ProcedureKey, resultAt: instant.AddSeconds(5),
            recordedAt: instant.AddSeconds(-60));
        var shared = Shared.Observation.RecordStored(s_duration.Variable, context, 12.50m);
        var restored = ObservationExchange.Import(s_duration, shared, s_scope);
        Assert.Equal(ObservationId.FromInt64(42), restored.Local.Id);
        Assert.Equal(TimeSpan.Zero, restored.Local.Time.Offset);
        Assert.Equal(s_now, restored.Local.Time);
        Assert.Equal(s_now.AddSeconds(-60), restored.Local.Recorded);

        var original = ObservationExchange.Export(s_duration, restored);
        Assert.Same(shared, original);
        Assert.Equal(instant.Offset, original.Context.Effective!.Start.Offset);
        Assert.Equal(instant.AddSeconds(5), original.Context.ResultAt);
        var second = MeasureCatalog.Create(ObservationShapeRegistry.Default,
            MeasureBinding.Duration(s_practice, s_duration.Variable, "prompted")).Resolve<Amount, decimal>(s_practice.Id);
        _ = Assert.Throws<ArgumentException>(() => ObservationExchange.Export(second, restored));
    }

    [Theory]
    [InlineData("case", AssessmentIssueCodes.ScopeMismatch)]
    [InlineData("source", AssessmentIssueCodes.ScopeMismatch)]
    [InlineData("procedure", AssessmentIssueCodes.ProcedureMismatch)]
    [InlineData("target", AssessmentIssueCodes.InvalidTarget)]
    [InlineData("revision", AssessmentIssueCodes.DefinitionConflict)]
    [InlineData("unit", AssessmentIssueCodes.DefinitionConflict)]
    [InlineData("missing", AssessmentIssueCodes.MissingResult)]
    [InlineData("null", AssessmentIssueCodes.InvalidRecordKey)]
    [InlineData("padding", AssessmentIssueCodes.InvalidRecordKey)]
    [InlineData("trailingNull", AssessmentIssueCodes.InvalidRecordKey)]
    [InlineData("zero", AssessmentIssueCodes.InvalidRecordKey)]
    [InlineData("large", AssessmentIssueCodes.InvalidRecordKey)]
    [InlineData("interval", AssessmentIssueCodes.UnrepresentableTime)]
    [InlineData("unknown", AssessmentIssueCodes.UnrepresentableTime)]
    [InlineData("early", AssessmentIssueCodes.UnrepresentableTime)]
    [InlineData("future", AssessmentIssueCodes.UnrepresentableTime)]
    [InlineData("observedTicks", AssessmentIssueCodes.UnrepresentableTime)]
    [InlineData("recordedTicks", AssessmentIssueCodes.UnrepresentableTime)]
    public void FailedImportDoesNotCreateAnObservation(string change, string expected)
    {
        var definition = change switch
        {
            "revision" => Variable.Quantity(new DefinitionId("duration", 2), MeasurementScale.Ratio,
                KnownUnits.Minute, new NumericDomain<decimal>(0, 240)),
            "unit" => Variable.Quantity(s_duration.Variable.Id, MeasurementScale.Ratio,
                KnownUnits.Second, new NumericDomain<decimal>(0, 240)),
            _ => s_duration.Variable,
        };
        var context = new Shared.ObservationContext(
            change == "case" ? "wrong" : s_scope.CaseKey,
            change switch
            {
                "null" => null,
                "padding" => "01",
                "trailingNull" => "1\0",
                "zero" => "0",
                "large" => "9007199254740992",
                _ => "1",
            },
            change switch
            {
                "interval" => Shared.EffectiveTime.During(s_now, s_now.AddMinutes(1)),
                "unknown" => null,
                "early" => Shared.EffectiveTime.At(Observation.MinimumObservationTime.AddMilliseconds(-1)),
                "observedTicks" => Shared.EffectiveTime.At(s_now.AddTicks(1)),
                _ => Shared.EffectiveTime.At(s_now),
            },
            change == "source" ? "wrong" : s_scope.SourceKey,
            change == "target" ? "word:1" : null,
            change == "procedure" ? "wrong" : s_duration.ProcedureKey,
            recordedAt: change switch
            {
                "future" => s_now.AddMilliseconds(-60001),
                "recordedTicks" => s_now.AddTicks(1),
                _ => null,
            });
        var shared = change == "missing"
            ? Shared.Observation.Missing(definition, context, Shared.MissingReason.Declined)
            : Shared.Observation.RecordStored(definition, context, 0m);

        Assert.False(ObservationExchange.TryImport(s_duration, shared, s_scope, out var result, out var issue));
        Assert.Null(result);
        Assert.Equal(expected, issue.Code);
        Assert.DoesNotContain(s_scope.CaseKey, issue.Message, StringComparison.Ordinal);
        var thrown = Assert.Throws<AssessmentIssueException>(() => ObservationExchange.Import(s_duration, shared, s_scope));
        Assert.Equal(issue.Code, thrown.Issue.Code);
        Assert.Equal(issue.Path, thrown.Issue.Path);
        Assert.Null(thrown.ParamName);
    }

    [Fact]
    public void RatingsBinariesAndCountsRoundTripIncludingZeroAndTheLargestCount()
    {
        Verify(MeasurementLevel.Ordinal, SpeechClarity.Clear, (byte)90, MeasureBinding.SpeechClarity);
        Verify(MeasurementLevel.Ordinal, Completeness.Partial, (byte)10, MeasureBinding.Completeness);
        Verify(MeasurementLevel.Ordinal, BehaviorFrequency.Never, (byte)0, MeasureBinding.BehaviorFrequency);
        Verify(MeasurementLevel.Nominal, Binary.False, false, MeasureBinding.Binary);
        Verify(MeasurementLevel.Absolute, Count.MaxValue, Count.MaxCountValue, MeasureBinding.AbsoluteCount);

        static void Verify<TValue, TStored>(MeasurementLevel level, TValue value, TStored stored,
            Func<Measure<TValue>, DefinitionId, string, MeasureBinding> bind)
            where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
        {
            var measure = new Measure<TValue>(new Uri("https://example.org/answer"), level, "Answer", "Question");
            var catalog = MeasureCatalog.Create(ObservationShapeRegistry.Default,
                bind(measure, new DefinitionId("answer", 1), "protocol"));
            var handle = catalog.Resolve<TValue, TStored>(measure.Id);
            var local = measure.CreateObservation(value, new FakeTimeProvider(s_now));
            var shared = ObservationExchange.Export(handle, local, s_scope);
            Assert.True(shared.HasValue);
            Assert.Equal(stored, shared.Value);
            var restored = ObservationExchange.Import(handle, shared, s_scope);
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
            var handle = MeasureCatalog.Create(shapes, MeasureBinding.SpeechClarity(word, new DefinitionId("word", 1),
                "single", TargetCodec.Integer<TestParameter>("word-v1", _ => throw rejection)))
                .Resolve<SpeechClarity, TestParameter, byte>(word.Id);
            var shared = Shared.Observation.RecordStored(handle.Variable, new Shared.ObservationContext(
                s_scope.CaseKey, "42", Shared.EffectiveTime.At(s_now), s_scope.SourceKey, "word-v1:17", "single"), (byte)90);

            Assert.False(ObservationExchange.TryImport(handle, shared, s_scope, out _, out var issue));
            Assert.Equal(AssessmentIssueCodes.InvalidTarget, issue.Code);
        }
    }

    [Fact]
    public void TargetedAnswersRequireTheRightSchemeAndKeepRepeatedAttempts()
    {
        var word = new Measure<SpeechClarity, TestParameter>(new Uri("https://example.org/word"),
            MeasurementLevel.Ordinal, "Clarity", "Clear?");
        var shapes = ObservationShapeRegistry.Default.WithShapes(
            [ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.SpeechClarityWord)]);
        var catalog = MeasureCatalog.Create(shapes, MeasureBinding.SpeechClarity(word,
            new DefinitionId("word", 1), "single", TargetCodec.Integer("word-v1", id => new TestParameter(id))));
        var handle = catalog.Resolve<SpeechClarity, TestParameter, byte>(word.Id);
        var clock = new FakeTimeProvider(s_now);
        var first = word.CreateObservation(new TestParameter(17), SpeechClarity.Unclear, clock);
        var second = word.CreateObservation(new TestParameter(17), SpeechClarity.Clear, clock);
        foreach (var local in new[] { first, second })
        {
            var exported = ObservationExchange.Export(handle, local, s_scope);
            Assert.Equal("word-v1:17", exported.Context.TargetKey);
            var imported = ObservationExchange.Import(handle, exported, s_scope);
            Assert.Equal(local.Id, imported.Local.Id);
            Assert.Equal(local.Parameter, imported.Local.Parameter);
            Assert.Equal(local.Value, imported.Local.Value);
            Assert.Same(exported, ObservationExchange.Export(handle, imported));
        }

        var bad = Shared.Observation.RecordStored(handle.Variable, new Shared.ObservationContext(
            s_scope.CaseKey, "42", Shared.EffectiveTime.At(s_now), s_scope.SourceKey, "item:17", "single"), (byte)90);
        Assert.False(ObservationExchange.TryImport(handle, bad, s_scope, out _, out var issue));
        Assert.Equal(AssessmentIssueCodes.InvalidTarget, issue.Code);
    }
}

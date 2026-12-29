// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

public sealed class MeasureCatalogTests
{
    private static readonly DefinitionId s_clarityId = new("speech.clarity", 1);
    private static readonly Uri s_ratingUri = new("https://example.org/clarity");
    private static readonly Measure<SpeechClarity> s_rating = new(s_ratingUri, MeasurementLevel.Ordinal, "Clarity", "Clear?");
    private static readonly ObservationShapeRegistry s_shapes = ObservationShapeRegistry.Default;

    [Fact]
    public void DuplicateBindingsAreIdempotentButCodesDoNotEstablishIdentity()
    {
        var clarity = MeasureBinding.SpeechClarity(s_rating, s_clarityId, "independent");
        var translated = Variable.Categorical<byte>(s_clarityId, MeasurementScale.Ordinal,
            new("unclear", 10, "Peu clair"), new("developing", 50, "En progrès"), new("clear", 90, "Clair"));
        var same = MeasureBinding.SpeechClarity(s_rating, translated, "independent");
        var catalog = MeasureCatalog.Create(s_shapes, clarity, same);

        _ = Assert.Single(catalog.Variables.Definitions);
        var handle = catalog.Resolve<SpeechClarity, byte>(s_rating.Id);
        Assert.Same(handle, catalog.Resolve(s_rating));
        Assert.Same(s_rating, handle.Measure);
        Assert.Same(clarity.Variable, handle.Variable);
        Assert.Equal(MeasureType.SpeechClarity, handle.Shape.MeasureType);
        Assert.False(catalog.TryResolve<Completeness, byte>(s_rating.Id, out var other, out var issue));
        Assert.Null(other);
        Assert.Equal(AssessmentIssueCodes.ShapeMismatch, issue.Code);
        Assert.False(catalog.TryResolve<SpeechClarity, byte>(default, out _, out issue));
        Assert.Equal(AssessmentIssueCodes.UnknownMeasure, issue.Code);
        var thrown = Assert.Throws<AssessmentIssueException>(() => catalog.Resolve<SpeechClarity, int>(s_rating.Id));
        Assert.Equal(AssessmentIssueCodes.ShapeMismatch, thrown.Issue.Code);
        Assert.Null(thrown.RowIndex);
        Assert.Equal("measure", thrown.Issue.Path);
        thrown = Assert.Throws<AssessmentIssueException>(() => catalog.Resolve<SpeechClarity, byte>(default));
        Assert.Equal(AssessmentIssueCodes.UnknownMeasure, thrown.Issue.Code);

        var reversed = Variable.Categorical<byte>(s_clarityId, MeasurementScale.Ordinal,
            new("clear", 90, "Clear"), new("developing", 50, "Developing"), new("unclear", 10, "Unclear"));
        _ = Assert.Throws<ArgumentException>(() => MeasureBinding.SpeechClarity(s_rating, reversed, "independent"));
        var completeness = new Measure<Completeness>(new Uri("https://example.org/complete"),
            MeasurementLevel.Ordinal, "Completion", "Complete?");
        var conflicting = MeasureBinding.Completeness(completeness, s_clarityId, "independent");
        _ = Assert.Throws<DefinitionConflictException>(() => MeasureCatalog.Create(s_shapes, clarity, conflicting));
    }

    [Fact]
    public void TypedLookupInfersTheStoredTypeFromTheMeasure()
    {
        var binary = new Measure<Binary>(new Uri("https://example.org/binary"),
            MeasurementLevel.Ordinal, "Binary", "Yes?");
        var progress = new Measure<Completeness>(new Uri("https://example.org/progress"),
            MeasurementLevel.Ordinal, "Progress", "Complete?");
        var frequency = new Measure<BehaviorFrequency>(new Uri("https://example.org/frequency"),
            MeasurementLevel.Ordinal, "Frequency", "How often?");
        var count = new Measure<Count>(new Uri("https://example.org/count"),
            MeasurementLevel.Absolute, "Count", "How many?");
        var catalog = MeasureCatalog.Create(s_shapes,
            MeasureBinding.Binary(binary, new DefinitionId("binary", 1), "p"),
            MeasureBinding.Completeness(progress, new DefinitionId("progress", 1), "p"),
            MeasureBinding.BehaviorFrequency(frequency, new DefinitionId("frequency", 1), "p"),
            MeasureBinding.AbsoluteCount(count, new DefinitionId("count", 1), "p"));

        Assert.Same(catalog.Resolve<Binary, bool>(binary.Id), catalog.Resolve(binary));
        Assert.Same(catalog.Resolve<Completeness, byte>(progress.Id), catalog.Resolve(progress));
        Assert.Same(catalog.Resolve<BehaviorFrequency, byte>(frequency.Id), catalog.Resolve(frequency));
        Assert.Same(catalog.Resolve<Count, ulong>(count.Id), catalog.Resolve(count));
    }

    [Fact]
    public void TypedLookupInfersBothTheParameterAndTheStoredType()
    {
        var shapes = s_shapes.WithShapes([
            ObservationShape.Create<Binary, TestParameter>(MeasureType.BinaryWord),
            ObservationShape.Create<Completeness, TestParameter>(MeasureType.CompletenessWord),
            ObservationShape.Create<BehaviorFrequency, TestParameter>(MeasureType.BehaviorFrequencyWord),
        ]);
        var codec = TargetCodec.Integer("word", id => new TestParameter(id));
        var binary = new Measure<Binary, TestParameter>(new Uri("https://example.org/binary"),
            MeasurementLevel.Ordinal, "Binary", "Yes?");
        var progress = new Measure<Completeness, TestParameter>(new Uri("https://example.org/progress"),
            MeasurementLevel.Ordinal, "Progress", "Complete?");
        var frequency = new Measure<BehaviorFrequency, TestParameter>(new Uri("https://example.org/frequency"),
            MeasurementLevel.Ordinal, "Frequency", "How often?");
        var catalog = MeasureCatalog.Create(shapes,
            MeasureBinding.Binary(binary, new DefinitionId("binary", 1), "p", codec),
            MeasureBinding.Completeness(progress, new DefinitionId("progress", 1), "p", codec),
            MeasureBinding.BehaviorFrequency(frequency, new DefinitionId("frequency", 1), "p", codec));

        Assert.Same(catalog.Resolve<Binary, TestParameter, bool>(binary.Id), catalog.Resolve(binary));
        Assert.Same(catalog.Resolve<Completeness, TestParameter, byte>(progress.Id), catalog.Resolve(progress));
        Assert.Same(catalog.Resolve<BehaviorFrequency, TestParameter, byte>(frequency.Id), catalog.Resolve(frequency));
    }

    [Fact]
    public void TypedLookupChecksDefinitionAndShapeButAllowsDifferentLabels()
    {
        var catalog = MeasureCatalog.Create(s_shapes, MeasureBinding.SpeechClarity(s_rating, s_clarityId, "p"));
        var renamed = new Measure<SpeechClarity>(s_ratingUri,
            MeasurementLevel.Ordinal, "Speech", "How clear?", sequence: 3);
        Assert.Same(s_rating, catalog.Resolve(renamed).Measure);
        _ = Assert.Throws<ArgumentNullException>("measure", () => catalog.Resolve((Measure<SpeechClarity>)null!));

        var otherUri = new Uri("https://example.org/other");
        var unknown = new Measure<SpeechClarity>(otherUri, MeasurementLevel.Ordinal, "Clarity", "Clear?");
        var wrongUri = Measure<SpeechClarity>.FromStoredDefinition(s_rating.Id, otherUri,
            MeasurementLevel.Ordinal, "Clarity", "Clear?", 0);
        var nominal = new Measure<SpeechClarity>(s_ratingUri, MeasurementLevel.Nominal, "Clarity", "Clear?");
        var word = new Measure<SpeechClarity, TestParameter>(s_ratingUri, MeasurementLevel.Ordinal, "Word", "Clear?");
        Assert.Equal(AssessmentIssueCodes.UnknownMeasure,
            Assert.Throws<AssessmentIssueException>(() => catalog.Resolve(unknown)).Issue.Code);
        Assert.Equal(AssessmentIssueCodes.DefinitionConflict,
            Assert.Throws<AssessmentIssueException>(() => catalog.Resolve(wrongUri)).Issue.Code);
        Assert.Equal(AssessmentIssueCodes.DefinitionConflict,
            Assert.Throws<AssessmentIssueException>(() => catalog.Resolve(nominal)).Issue.Code);
        Assert.Equal(AssessmentIssueCodes.ShapeMismatch,
            Assert.Throws<AssessmentIssueException>(() => catalog.Resolve(word)).Issue.Code);
    }

    // Shared files hold these keys and codes, so they must not change. A label can.
    [Fact]
    public void StandardDefinitionsKeepTheirPublishedKeysAndCodes()
    {
        var id = new DefinitionId("standard", 1);
        static Measure<T> Ordinal<T>() where T : struct, IEquatable<T>, IMeasureValue
        {
            return new(s_ratingUri, MeasurementLevel.Ordinal, "Standard", "Standard?");
        }

        static string Codes(MeasureBinding binding)
        {
            return string.Join(' ', binding.Variable.DescribeDomain().Categories!.Select(c => $"{c.Key}={c.Code}"));
        }

        Assert.Equal("unclear=10 developing=50 clear=90", Codes(MeasureBinding.SpeechClarity(Ordinal<SpeechClarity>(), id, "p")));
        Assert.Equal("partial=10 developing=50 complete=90", Codes(MeasureBinding.Completeness(Ordinal<Completeness>(), id, "p")));
        Assert.Equal("never=0 emerging=10 developing=50 achieved=90",
            Codes(MeasureBinding.BehaviorFrequency(Ordinal<BehaviorFrequency>(), id, "p")));
        Assert.Equal("false=False true=True", Codes(MeasureBinding.Binary(Ordinal<Binary>(), id, "p")));

        var count = new Measure<Count>(s_ratingUri, MeasurementLevel.Absolute, "Count", "How many?");
        var counts = Assert.IsType<VariableDefinition<ulong>>(MeasureBinding.AbsoluteCount(count, id, "p").Variable);
        var range = Assert.IsType<NumericDomain<ulong>>(counts.Domain);
        Assert.Equal((0UL, 9007199254740991UL), (range.Minimum, range.Maximum));
    }

    [Fact]
    public void RejectsChangesInProcedureRevisionOrUriMapping()
    {
        var first = MeasureBinding.SpeechClarity(s_rating, s_clarityId, "independent");
        var prompted = MeasureBinding.SpeechClarity(s_rating, s_clarityId, "prompted");
        var revised = MeasureBinding.SpeechClarity(s_rating, new DefinitionId(s_clarityId.Key, 2), "independent");
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(s_shapes, first, prompted));
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(s_shapes, first, revised));
        var wrongId = Measure<SpeechClarity>.FromStoredDefinition(s_rating.Id, new Uri("https://example.org/other"),
            MeasurementLevel.Ordinal, "Clarity", "Clear?", 0);
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(s_shapes,
            MeasureBinding.SpeechClarity(wrongId, s_clarityId, "independent")));
        _ = Assert.Throws<ArgumentException>(() => MeasureBinding.SpeechClarity(s_rating, s_clarityId, " "));
    }

    [Fact]
    public void SameCompactIdentifierCannotChangeUnitsOrExtensivity()
    {
        var uri = new Uri("https://example.org/practice");
        var minutes = new Measure<Amount>(uri, MeasurementLevel.Ratio, "Practice", "Time", unit: "min");
        var seconds = new Measure<Amount>(uri, MeasurementLevel.Ratio, "Practice", "Time", unit: "s");
        var extensive = new Measure<Amount>(uri, MeasurementLevel.Ratio, "Practice", "Time", unit: "min", isExtensive: true);
        Assert.Equal(minutes.Id, seconds.Id);
        var id = new DefinitionId("duration", 1);
        var original = MeasureBinding.Duration(minutes, id, "timer", 240m);
        var catalog = MeasureCatalog.Create(s_shapes, original);
        Assert.Same(catalog.Resolve<Amount, decimal>(minutes.Id), catalog.Resolve(minutes));
        Assert.Equal(AssessmentIssueCodes.DefinitionConflict,
            Assert.Throws<AssessmentIssueException>(() => catalog.Resolve(seconds)).Issue.Code);
        Assert.Equal(AssessmentIssueCodes.DefinitionConflict,
            Assert.Throws<AssessmentIssueException>(() => catalog.Resolve(extensive)).Issue.Code);
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(s_shapes, original,
            MeasureBinding.Duration(seconds, id, "timer", 240m)));
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(s_shapes, original,
            MeasureBinding.Duration(extensive, id, "timer", 240m)));
        var supplied = Variable.Quantity(id, MeasurementScale.Ratio, KnownUnits.Second, new NumericDomain<decimal>(0, 240));
        _ = Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(minutes, supplied, "timer"));
        _ = Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(minutes, id, "timer", decimal.MaxValue));
        var legacy = Measure<Amount>.FromStoredDefinition(minutes.Id, uri, MeasurementLevel.Ratio, "Practice", "Time", 0);
        _ = Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(legacy, id, "timer", 240m));
        var mass = new Measure<Amount>(uri, MeasurementLevel.Ratio, "Mass", "Mass", unit: "kg");
        _ = Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(mass, id, "timer", 240m));
    }

    [Fact]
    public void ParameterizedBindingRequiresTheRegisteredShapeAndConsistentScheme()
    {
        var word = new Measure<SpeechClarity, TestParameter>(s_ratingUri, MeasurementLevel.Ordinal, "Clarity", "Clear?");
        var first = MeasureBinding.SpeechClarity(word, s_clarityId, "test", TargetCodec.Integer("word", Decode));
        var second = MeasureBinding.SpeechClarity(word, s_clarityId, "test", TargetCodec.Integer("symbol", Decode));
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(s_shapes, first));
        var registry = s_shapes.WithShapes([ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.SpeechClarityWord)]);
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(registry, first, second));
        var catalog = MeasureCatalog.Create(registry, first, first);
        Assert.False(catalog.TryResolve<SpeechClarity, byte>(word.Id, out _, out _));
        var registered = catalog.Resolve<SpeechClarity, TestParameter, byte>(word.Id);
        Assert.Same(registered, catalog.Resolve(word));
        Assert.Equal("word", registered.Target.Scheme);
        Assert.Equal(MeasureType.SpeechClarityWord, registered.Shape.MeasureType);

        static TestParameter Decode(ulong id)
        {
            return new(id);
        }
    }

    [Theory]
    [InlineData("other:1")]
    [InlineData("word:")]
    [InlineData("word:01")]
    [InlineData("word:00000000000000001")]
    [InlineData("word:+1")]
    [InlineData("word:1\0")]
    [InlineData("word:1:2")]
    [InlineData("word:9007199254740992")]
    public void InvalidIntegerTargetsNeverReachTheDecoder(string key)
    {
        var codec = TargetCodec.Integer<TestParameter>("word", _ => throw new InvalidOperationException());
        _ = Assert.ThrowsAny<ArgumentException>(() => codec.Decode(key));
        Assert.False(codec.TryDecode(key, out var invalid));
        Assert.Equal(default, invalid);
    }

    [Fact]
    public void TryConversionDistinguishesRejectedTargetsFromDecoderFailures()
    {
        var rejected = TargetCodec.Integer<TestParameter>("word", _ => throw new FormatException());
        Assert.False(rejected.TryDecode(null, out _));
        Assert.False(rejected.TryDecode("word:1", out var target));
        Assert.Equal(default, target);
        Assert.False(rejected.TryEncode(new TestParameter(1), out var key));
        Assert.Null(key);

        var broken = TargetCodec.Integer<TestParameter>("word", _ => throw new InvalidOperationException());
        _ = Assert.Throws<InvalidOperationException>(() => broken.TryDecode("word:1", out _));
        _ = Assert.Throws<InvalidOperationException>(() => broken.TryEncode(new TestParameter(1), out _));
    }

    [Theory]
    [InlineData("word:0", 0UL)]
    [InlineData("word:9007199254740991", IObservationParameter.MaxIntegerId)]
    public void IntegerTargetsRoundTripAtBothLimits(string key, ulong id)
    {
        var codec = TargetCodec.Integer("word", value => new TestParameter(value));
        var parameter = new TestParameter(id);
        Assert.Equal(parameter, codec.Decode(key));
        Assert.Equal(key, codec.Encode(parameter));
        Assert.True(codec.TryEncode(parameter, out var encoded));
        Assert.Equal(key, encoded);
        Assert.True(codec.TryDecode(encoded, out var decoded));
        Assert.Equal(parameter, decoded);
    }

    [Fact]
    public void TargetErrorsNameTheCallersArgument()
    {
        var integer = TargetCodec.Integer("word", id => new TestParameter(id));

        _ = Assert.Throws<ArgumentNullException>("key", () => integer.Decode(null!));
        _ = Assert.Throws<ArgumentException>("key", () => integer.Decode("word:x"));
        _ = Assert.Throws<ArgumentOutOfRangeException>("key", () => TargetCodec.Integer("word", _ => new TestParameter(ulong.MaxValue)).Decode("word:1"));
        _ = Assert.Throws<ArgumentException>("parameter", () =>
            TargetCodec.Text("word", _ => new TestParameter(1)).Encode(new TestParameter(1)));
        _ = Assert.Throws<ArgumentOutOfRangeException>("parameter", () => integer.Encode(new TestParameter(ulong.MaxValue)));
        _ = Assert.Throws<ArgumentException>("parameter", () =>
            TargetCodec.Integer("word", _ => new TestParameter(2)).Encode(new TestParameter(1)));
        _ = Assert.Throws<ArgumentNullException>("rule", () =>
            MeasureBinding.SpeechClarity(s_rating, s_clarityId, "independent").WithAggregation(null!));
        _ = Assert.Throws<ArgumentException>("bindings", () => MeasureCatalog.Create(s_shapes, [null!]));
    }

    [Fact]
    public void TextTargetsUseTheParameterLimitsInUtf16CodeUnits()
    {
        Assert.Equal(1, IObservationParameter.MinTextLength);
        Assert.Equal(16, IObservationParameter.MaxTextLength);
        var codec = TargetCodec.Text("item", id => new TextParameter(id));
        var shortest = new string('a', IObservationParameter.MinTextLength);
        var longest = new string('a', IObservationParameter.MaxTextLength - 2) + "\U0001F600";
        foreach (var id in new[] { shortest, longest })
        {
            var parameter = new TextParameter(id);
            Assert.Equal("item:" + id, codec.Encode(parameter));
            Assert.Equal(parameter, codec.Decode("item:" + id));
        }

        foreach (var id in new[] { shortest[..^1], longest + "a" })
        {
            var parameter = new TextParameter(id);
            _ = Assert.Throws<ArgumentException>("parameter", () => codec.Encode(parameter));
            _ = Assert.Throws<ArgumentException>("key", () => codec.Decode("item:" + id));
            Assert.False(codec.TryEncode(parameter, out _));
            Assert.False(codec.TryDecode("item:" + id, out _));
        }
    }

    [Fact]
    public void TargetsPreserveTextAndRejectLossyEncodings()
    {
        var text = TargetCodec.Text("item", id => new TextParameter(id));
        var original = new TextParameter("00:Ab");
        Assert.True(text.TryEncode(original, out var encoded));
        Assert.True(text.TryDecode(encoded, out var decoded));
        Assert.Equal(original, decoded);
        Assert.Equal("item:00:Ab", text.Encode(original));
        Assert.Equal(original, text.Decode("item:00:Ab"));
        _ = Assert.Throws<ArgumentException>("parameter", () => text.Encode(new TextParameter("a\uD800")));
        _ = Assert.Throws<ArgumentException>("key", () => text.Decode("item:\uDC00a"));
        Assert.Equal("item:\U0001F600", text.Encode(new TextParameter("\U0001F600")));
        var lossy = TargetCodec.Integer("word", id => new TestParameter(id % 10));
        Assert.False(lossy.TryEncode(new TestParameter(17), out var key));
        Assert.Null(key);
        _ = Assert.Throws<ArgumentException>(() => lossy.Encode(new TestParameter(17)));
        var changed = TargetCodec.Text("item", _ => new TextParameter("00:ab"));
        _ = Assert.Throws<ArgumentException>("key", () => changed.Decode("item:00:Ab"));
        _ = Assert.Throws<ArgumentException>(() => TargetCodec.Text("bad:key", id => new TextParameter(id)));
    }
}

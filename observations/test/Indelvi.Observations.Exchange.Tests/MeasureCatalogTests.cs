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

    // Shared files hold these keys and codes, so they must not change. A label can.
    [Fact]
    public void StandardDefinitionsKeepTheirPublishedKeysAndCodes()
    {
        var id = new DefinitionId("standard", 1);
        static Measure<T> Ordinal<T>() where T : struct, IEquatable<T>, IObservationValue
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
        var wrongId = new Measure<SpeechClarity>(s_rating.Id, new Uri("https://example.org/other"),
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
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(s_shapes, original,
            MeasureBinding.Duration(seconds, id, "timer", 240m)));
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(s_shapes, original,
            MeasureBinding.Duration(extensive, id, "timer", 240m)));
        var supplied = Variable.Quantity(id, MeasurementScale.Ratio, KnownUnits.Second, new NumericDomain<decimal>(0, 240));
        _ = Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(minutes, supplied, "timer"));
        _ = Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(minutes, id, "timer", decimal.MaxValue));
        var legacy = new Measure<Amount>(minutes.Id, uri, MeasurementLevel.Ratio, "Practice", "Time", 0);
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
    public void TargetsPreserveTextAndRejectLossyEncodings()
    {
        var text = TargetCodec.Text("item", id => new TextParameter(id));
        var original = new TextParameter("00:Ab");
        Assert.Equal("item:00:Ab", text.Encode(original));
        Assert.Equal(original, text.Decode("item:00:Ab"));
        _ = Assert.Throws<ArgumentException>(() => text.Decode("item:"));
        _ = Assert.Throws<ArgumentException>(() => text.Decode("item:12345678901234567"));
        _ = Assert.Throws<ArgumentException>("parameter", () => text.Encode(new TextParameter("a\uD800")));
        _ = Assert.Throws<ArgumentException>("key", () => text.Decode("item:\uDC00a"));
        Assert.Equal("item:\U0001F600", text.Encode(new TextParameter("\U0001F600")));
        var lossy = TargetCodec.Integer("word", id => new TestParameter(id % 10));
        _ = Assert.Throws<ArgumentException>(() => lossy.Encode(new TestParameter(17)));
        var changed = TargetCodec.Text("item", _ => new TextParameter("00:ab"));
        _ = Assert.Throws<ArgumentException>("key", () => changed.Decode("item:00:Ab"));
        _ = Assert.Throws<ArgumentException>(() => TargetCodec.Text("bad:key", id => new TextParameter(id)));
    }
}

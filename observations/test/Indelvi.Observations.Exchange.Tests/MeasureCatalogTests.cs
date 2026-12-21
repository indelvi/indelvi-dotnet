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
    [InlineData("word:01")]
    [InlineData("word:+1")]
    [InlineData("word:1:2")]
    [InlineData("word:9007199254740992")]
    public void IntegerTargetsRejectOtherSchemesAndNoncanonicalIdentifiers(string key)
    {
        var codec = TargetCodec.Integer("word", id => new TestParameter(id));
        _ = Assert.ThrowsAny<ArgumentException>(() => codec.Decode(key));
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
        var lossy = TargetCodec.Integer("word", id => new TestParameter(id % 10));
        _ = Assert.Throws<ArgumentException>(() => lossy.Encode(new TestParameter(17)));
        _ = Assert.Throws<ArgumentException>(() => TargetCodec.Text("bad:key", id => new TextParameter(id)));
    }

    private readonly record struct TextParameter(string Id) : IObservationParameter
    {
        public MeasurementParameterType ParameterType => MeasurementParameterType.Text;
        public ulong GetIntegerId()
        {
            throw new NotSupportedException();
        }

        public ReadOnlySpan<char> GetTextId()
        {
            return Id;
        }
    }
}

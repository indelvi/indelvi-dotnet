// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

public sealed class MeasureCatalogueTests
{
    private static readonly DefinitionId ClarityId = new("speech.clarity", 1);
    private static readonly Uri RatingUri = new("https://example.org/clarity");
    private static readonly Measure<SpeechClarity> Rating = new(RatingUri, MeasurementLevel.Ordinal, "Clarity", "Clear?");
    private static readonly ObservationShapeRegistry Shapes = ObservationShapeRegistry.Default;

    [Fact]
    public void DuplicateBindingsAreIdempotentButCodesDoNotEstablishIdentity()
    {
        var clarity = MeasureBinding.SpeechClarity(Rating, ClarityId, "independent");
        var translated = Variable.Categorical<byte>(ClarityId, MeasurementScale.Ordinal,
            new("unclear", 10, "Peu clair"), new("developing", 50, "En progrès"), new("clear", 90, "Clair"));
        var same = MeasureBinding.SpeechClarity(Rating, translated, "independent");
        var catalogue = MeasureCatalogue.Create(Shapes, clarity, same);

        Assert.Single(catalogue.Variables.Definitions);
        var handle = catalogue.Resolve<SpeechClarity, byte>(Rating.Id);
        Assert.Same(Rating, handle.Measure);
        Assert.Same(clarity.Variable, handle.Variable);
        Assert.Equal(MeasureType.SpeechClarity, handle.Shape.MeasureType);
        Assert.False(catalogue.TryResolve<Completeness, byte>(Rating.Id, out var other, out var issue));
        Assert.Null(other);
        Assert.Equal("ShapeMismatch", issue.Code);
        Assert.False(catalogue.TryResolve<SpeechClarity, byte>(default, out _, out issue));
        Assert.Equal("UnknownMeasure", issue.Code);
        Assert.Throws<ArgumentException>(() => catalogue.Resolve<SpeechClarity, int>(Rating.Id));

        var reversed = Variable.Categorical<byte>(ClarityId, MeasurementScale.Ordinal,
            new("clear", 90, "Clear"), new("developing", 50, "Developing"), new("unclear", 10, "Unclear"));
        Assert.Throws<ArgumentException>(() => MeasureBinding.SpeechClarity(Rating, reversed, "independent"));
        var completeness = new Measure<Completeness>(new Uri("https://example.org/complete"),
            MeasurementLevel.Ordinal, "Completion", "Complete?");
        var conflicting = MeasureBinding.Completeness(completeness, ClarityId, "independent");
        Assert.Throws<DefinitionConflictException>(() => MeasureCatalogue.Create(Shapes, clarity, conflicting));
    }

    [Fact]
    public void RejectsChangesInProcedureRevisionOrUriMapping()
    {
        var first = MeasureBinding.SpeechClarity(Rating, ClarityId, "independent");
        var prompted = MeasureBinding.SpeechClarity(Rating, ClarityId, "prompted");
        var revised = MeasureBinding.SpeechClarity(Rating, new DefinitionId(ClarityId.Key, 2), "independent");
        Assert.Throws<ArgumentException>(() => MeasureCatalogue.Create(Shapes, first, prompted));
        Assert.Throws<ArgumentException>(() => MeasureCatalogue.Create(Shapes, first, revised));
        var wrongId = new Measure<SpeechClarity>(Rating.Id, new Uri("https://example.org/other"),
            MeasurementLevel.Ordinal, "Clarity", "Clear?", 0);
        Assert.Throws<ArgumentException>(() => MeasureCatalogue.Create(Shapes,
            MeasureBinding.SpeechClarity(wrongId, ClarityId, "independent")));
        Assert.Throws<ArgumentException>(() => MeasureBinding.SpeechClarity(Rating, ClarityId, " "));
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
        Assert.Throws<ArgumentException>(() => MeasureCatalogue.Create(Shapes, original,
            MeasureBinding.Duration(seconds, id, "timer", 240m)));
        Assert.Throws<ArgumentException>(() => MeasureCatalogue.Create(Shapes, original,
            MeasureBinding.Duration(extensive, id, "timer", 240m)));
        var supplied = Variable.Quantity(id, MeasurementScale.Ratio, KnownUnits.Second, new NumericDomain<decimal>(0, 240));
        Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(minutes, supplied, "timer"));
        Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(minutes, id, "timer", decimal.MaxValue));
        var legacy = new Measure<Amount>(minutes.Id, uri, MeasurementLevel.Ratio, "Practice", "Time", 0);
        Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(legacy, id, "timer", 240m));
        var mass = new Measure<Amount>(uri, MeasurementLevel.Ratio, "Mass", "Mass", unit: "kg");
        Assert.Throws<ArgumentException>(() => MeasureBinding.Duration(mass, id, "timer", 240m));
    }

    [Fact]
    public void ParameterisedBindingRequiresTheRegisteredShapeAndConsistentScheme()
    {
        var word = new Measure<SpeechClarity, TestParameter>(RatingUri, MeasurementLevel.Ordinal, "Clarity", "Clear?");
        var first = MeasureBinding.SpeechClarity(word, ClarityId, "test", TargetCodec.Integer("word", Decode));
        var second = MeasureBinding.SpeechClarity(word, ClarityId, "test", TargetCodec.Integer("symbol", Decode));
        Assert.Throws<ArgumentException>(() => MeasureCatalogue.Create(Shapes, first));
        var registry = Shapes.WithShapes([ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.SpeechClarityWord)]);
        Assert.Throws<ArgumentException>(() => MeasureCatalogue.Create(registry, first, second));
        var catalogue = MeasureCatalogue.Create(registry, first, first);
        Assert.False(catalogue.TryResolve<SpeechClarity, byte>(word.Id, out _, out _));
        var registered = catalogue.Resolve<SpeechClarity, TestParameter, byte>(word.Id);
        Assert.Equal("word", registered.Target.Scheme);
        Assert.Equal(MeasureType.SpeechClarityWord, registered.Shape.MeasureType);

        static TestParameter Decode(ulong id) => new(id);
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
        Assert.ThrowsAny<ArgumentException>(() => codec.Decode(key));
    }

    [Fact]
    public void TargetErrorsNameTheCallersArgument()
    {
        var integer = TargetCodec.Integer("word", id => new TestParameter(id));

        Assert.Throws<ArgumentNullException>("key", () => integer.Decode(null!));
        Assert.Throws<ArgumentException>("key", () => integer.Decode("word:x"));
        Assert.Throws<ArgumentOutOfRangeException>("key", () => TargetCodec.Integer("word", _ => new TestParameter(ulong.MaxValue)).Decode("word:1"));
        Assert.Throws<ArgumentException>("parameter", () =>
            TargetCodec.Text("word", _ => new TestParameter(1)).Encode(new TestParameter(1)));
        Assert.Throws<ArgumentOutOfRangeException>("parameter", () => integer.Encode(new TestParameter(ulong.MaxValue)));
        Assert.Throws<ArgumentException>("parameter", () =>
            TargetCodec.Integer("word", _ => new TestParameter(2)).Encode(new TestParameter(1)));
        Assert.Throws<ArgumentNullException>("binding", () =>
            ((IMeasureBinding)null!).WithAggregation(AggregationRule.Descriptive));
    }

    [Fact]
    public void TargetsPreserveTextAndRejectLossyEncodings()
    {
        var text = TargetCodec.Text("item", id => new TextParameter(id));
        var original = new TextParameter("00:Ab");
        Assert.Equal("item:00:Ab", text.Encode(original));
        Assert.Equal(original, text.Decode("item:00:Ab"));
        Assert.Throws<ArgumentException>(() => text.Decode("item:"));
        Assert.Throws<ArgumentException>(() => text.Decode("item:12345678901234567"));
        var lossy = TargetCodec.Integer("word", id => new TestParameter(id % 10));
        Assert.Throws<ArgumentException>(() => lossy.Encode(new TestParameter(17)));
        Assert.Throws<ArgumentException>(() => TargetCodec.Text("bad:key", id => new TextParameter(id)));
    }

    private readonly record struct TextParameter(string Id) : IObservationParameter
    {
        public MeasurementParameterType ParameterType => MeasurementParameterType.Text;
        public ulong GetIntegerId() => throw new NotSupportedException();
        public ReadOnlySpan<char> GetTextId() => Id;
    }
}

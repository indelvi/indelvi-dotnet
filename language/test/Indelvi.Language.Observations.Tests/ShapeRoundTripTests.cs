// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Observations;
using Indelvi.Speech;
using Microsoft.Extensions.Time.Testing;

namespace Indelvi.Language;

/// <summary>
/// A measure and observations of every registered shape, written and read back as JSON.
/// </summary>
public sealed class ShapeRoundTripTests
{
    private static readonly JsonSerializerOptions s_reflectedOptions =
        LanguageObservationShapes.Registry.CreateJsonOptions(new DefaultJsonTypeInfoResolver());

    private static readonly JsonSerializerOptions s_concreteOptions = new() { TypeInfoResolver = LanguageJson.Resolver };

    private static readonly FakeTimeProvider s_time = new(new DateTimeOffset(2025, 6, 1, 9, 30, 15, 250, TimeSpan.Zero));

    private static readonly WordId s_word = new(420048260031);
    private static readonly SentenceId s_sentence = new(420048260032);
    private static readonly ChecklistItemId s_item = new(420048260033);

    private static readonly Dictionary<Type, Case> s_cases = new Case[]
    {
        CreateCase(TestMeasures.BinaryMeasure, Binary.True),
        CreateCase(TestMeasures.AmountMeasure, (Amount)42.123m),
        CreateCase(CreateMeasure<Count>(), (Count)42),
        CreateCase(CreateMeasure<BehaviorFrequency>(), BehaviorFrequency.Developing),
        CreateCase(CreateMeasure<SpeechClarity>(), SpeechClarity.Clear),
        CreateCase(CreateMeasure<Completeness>(), Completeness.Developing),
        CreateCase(SpeechSound.VoicedPostalveolarAffricate, Binary.True),
        CreateCase(s_word, Binary.False),
        CreateCase(s_sentence, Binary.True),
        CreateCase(s_item, Binary.True),
        CreateCase(Phonemes.English.ay.Abstraction, BehaviorFrequency.Achieved),
        CreateCase(s_word, BehaviorFrequency.Emerging),
        CreateCase(s_sentence, BehaviorFrequency.Never),
        CreateCase(s_item, BehaviorFrequency.Developing),
        CreateCase(Phonemes.English.ch.Abstraction, SpeechClarity.Developing),
        CreateCase(s_word, SpeechClarity.Unclear),
        CreateCase(s_sentence, SpeechClarity.Clear),
        CreateCase(s_item, SpeechClarity.Clear),
        CreateCase(SpeechSound.CloseCentralUnroundedVowel, Completeness.Partial),
        CreateCase(s_word, Completeness.Complete),
        CreateCase(s_sentence, Completeness.Developing),
        CreateCase(s_item, Completeness.Partial),
    }.ToDictionary(static c => c.Observation.GetType());

    public static TheoryData<MeasureType> MeasureTypes =>
        [.. LanguageObservationShapes.Registry.Shapes.Select(static s => s.MeasureType)];

    [Theory]
    [MemberData(nameof(MeasureTypes))]
    public void AMeasure_ReadsBackAsItsShape(MeasureType measureType)
    {
        var (shape, values) = GetCase(measureType);

        AssertRoundTrips(values.Measure, shape.MeasureDerivedType, $"{{\"type\":{(int)measureType},");
    }

    [Theory]
    [MemberData(nameof(MeasureTypes))]
    public void AnObservation_ReadsBackAsItsShape(MeasureType measureType)
    {
        var (shape, values) = GetCase(measureType);

        Assert.Null(values.Observation.Recorded);
        _ = Assert.NotNull(values.Historical.Recorded);

        AssertRoundTrips(values.Observation, shape.ObservationDerivedType, $"{{\"d\":{(int)measureType},");
        AssertRoundTrips(values.Historical, shape.ObservationDerivedType, $"{{\"d\":{(int)measureType},");
    }

    private static (ObservationShape Shape, Case Values) GetCase(MeasureType measureType)
    {
        Assert.True(LanguageObservationShapes.Registry.TryGetShape(measureType, out var shape));
        return (shape, s_cases[shape.ObservationDerivedType]);
    }

    private static void AssertRoundTrips<TBase>(TBase value, Type shape, string start)
        where TBase : class
    {
        // As the base type, which needs the discriminator.
        foreach (var options in new[] { s_reflectedOptions, LanguageJson.Options })
        {
            var json = JsonSerializer.Serialize(value, options);

            Assert.StartsWith(start, json, StringComparison.Ordinal);
            AssertSame(value, JsonSerializer.Deserialize<TBase>(json, options), shape);
        }

        // As the shape's own type, which needs neither the registry nor the discriminator.
        foreach (var options in new[] { JsonSerializerOptions.Default, s_concreteOptions })
        {
            var json = JsonSerializer.Serialize(value, shape, options);

            AssertSame(value, JsonSerializer.Deserialize(json, shape, options), shape);
        }
    }

    // Equality compares the answers and identifiers. Equivalent compares the descriptive properties that a
    // measure's equality ignores.
    private static void AssertSame(object expected, object? actual, Type shape)
    {
        Assert.IsType(shape, actual);
        Assert.Equal(expected, actual);
        Assert.Equivalent(expected, actual, strict: true);
    }

    private static Case CreateCase<TValue>(Measure<TValue> measure, TValue value)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        return new Case(
            measure,
            Observation.Create(measure, value, s_time),
            Observation.CreateHistorical(measure, value, s_time.GetUtcNow().AddDays(-3), s_time));
    }

    private static Case CreateCase<TParam, TValue>(TParam parameter, TValue value)
        where TParam : struct, IEquatable<TParam>
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        var measure = new Measure<TValue, TParam>(
            CreateUri(typeof(TValue), typeof(TParam)), value.StrongestLevel, "Test measure", "[subject] does it", 1000);

        return new Case(
            measure,
            Observation.Create(measure, parameter, value, s_time),
            Observation.CreateHistorical(measure, parameter, value, s_time.GetUtcNow().AddDays(-3), s_time));
    }

    private static Measure<TValue> CreateMeasure<TValue>()
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        return new Measure<TValue>(
            CreateUri(typeof(TValue)), default(TValue).StrongestLevel, "Test measure", "[subject] does it", 1000);
    }

    private static Uri CreateUri(params Type[] types)
    {
        return new Uri($"https://example.test/measures/{string.Join('-', types.Select(static t => t.Name))}");
    }

    private sealed record Case(Measure Measure, Observation Observation, Observation Historical);
}

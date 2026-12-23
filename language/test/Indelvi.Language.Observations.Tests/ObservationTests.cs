// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Indelvi.Observations;
using Indelvi.Speech;
using Microsoft.Extensions.Time.Testing;

namespace Indelvi.Language;

public sealed class ObservationTests
{
    [Fact]
    public void Create_SpeechSound_BehaviorFrequency()
    {
        var tp = new FakeTimeProvider();
        var now = new DateTimeOffset(2025, 6, 1, 9, 30, 15, 250, TimeSpan.Zero);
        tp.SetUtcNow(now);
        var observation = Observation.Create(
            TestMeasures.BehaviorFrequencySpeechSoundMeasure,
            SpeechSound.CloseCentralUnroundedVowel,
            BehaviorFrequency.Developing,
            tp);
        Assert.Equal(SpeechSound.CloseCentralUnroundedVowel, observation.Parameter);
        Assert.Equal(BehaviorFrequency.Developing, observation.Value);
        Assert.Equal(now, observation.Time);
    }

    [Fact]
    public void Create_SpeechSound_BehaviorFrequency_Historic()
    {
        var tp = new FakeTimeProvider();
        var now = new DateTimeOffset(2025, 6, 1, 9, 30, 15, 250, TimeSpan.Zero);
        tp.SetUtcNow(now);
        var observation = Observation.CreateHistorical(
            TestMeasures.BehaviorFrequencySpeechSoundMeasure,
            SpeechSound.CloseCentralUnroundedVowel,
            BehaviorFrequency.Developing,
            now.AddDays(-7),
            tp);
        Assert.Equal(SpeechSound.CloseCentralUnroundedVowel, observation.Parameter);
        Assert.Equal(BehaviorFrequency.Developing, observation.Value);
        Assert.Equal(now, observation.Recorded);
        Assert.Equal(now.AddDays(-7), observation.Time);
    }

    [Fact]
    public void SerializeDeserialize_SpeechSound_BehaviorFrequency_Historic()
    {
        var tp = new FakeTimeProvider();
        var now = new DateTimeOffset(2025, 6, 1, 9, 30, 15, 250, TimeSpan.Zero);
        tp.SetUtcNow(now);
        var observation = Observation.CreateHistorical(
            TestMeasures.BehaviorFrequencySpeechSoundMeasure,
            SpeechSound.CloseCentralUnroundedVowel,
            BehaviorFrequency.Developing,
            now.AddDays(-7),
            tp);
        var json = JsonSerializer.Serialize(observation);
        var deserialized = JsonSerializer.Deserialize<Observation<BehaviorFrequency, SpeechSound>>(json);
        Assert.NotNull(deserialized);
        Assert.Equal(observation.Id, deserialized.Id);
        Assert.Equal(SpeechSound.CloseCentralUnroundedVowel, deserialized.Parameter);
        Assert.Equal(BehaviorFrequency.Developing, deserialized.Value);
        Assert.Equal(now, deserialized.Recorded);
        Assert.Equal(now.AddDays(-7), deserialized.Time);
    }

    [Fact]
    public void JsonRoundtrip()
    {
        Observation[] observations =
        [
            Observation.Create(TestMeasures.BinaryMeasure, true),
            Observation.Create(TestMeasures.CountMeasure, (Count)42),
            Observation.Create(TestMeasures.AmountMeasure, (Amount)42.0m),
            Observation.Create(TestMeasures.BinarySpeechSoundMeasure, Phonemes.English.ay.Abstraction, true),
            Observation.Create(TestMeasures.BinarySpeechSoundMeasure, Phonemes.English.ch.Abstraction, false),
        ];

        foreach (var observation in observations)
        {
            AssertJson.Roundtrip(observation, LanguageJson.Observation);
        }
    }

    [Fact]
    public void JsonSmokeTest_Param_Concrete()
    {
        // Arrange
        const string expected = /*lang=json,strict*/ """{"i":3840829473618409,"t":1733011200000,"m":203189995833,"p":"e\u026A","v":90}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var observation = new Observation<BehaviorFrequency, SpeechSound>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            Phonemes.English.ay.Abstraction,
            BehaviorFrequency.Achieved,
            timeProvider);

        // Act
        var json = JsonSerializer.Serialize(observation, JsonContext.Default.ObservationBehaviorFrequencySpeechSound);

        // Assert
        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonSmokeTest_Param_Interface()
    {
        // Arrange
        const string expected = /*lang=json,strict*/ """{"i":3840829473618409,"m":203189995833,"t":1733011200000,"v":90,"p":"e\u026A"}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var observation = new Observation<BehaviorFrequency, SpeechSound>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            Phonemes.English.ay.Abstraction,
            BehaviorFrequency.Achieved,
            timeProvider);

        // Act
        var json = JsonSerializer.Serialize(observation, JsonContext.Default.IObservation);

        // Assert
        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonInterfaceToConcreteRoundtrip_Param()
    {
        // Arrange
        var observation = Observation.Create(TestMeasures.BinarySpeechSoundMeasure, Phonemes.English.ay.Abstraction, Binary.True);

        // Act
        var json = JsonSerializer.Serialize(observation, JsonContext.Default.IObservation);
        var deserialized = JsonSerializer.Deserialize(json, JsonContext.Default.ObservationBinarySpeechSound);

        // Assert
        Assert.Equal(observation, deserialized);
    }

    [Fact]
    public void JsonRoundtrip_AllVariants()
    {
        var word = WordId.GetRandomId();
        var sentence = SentenceId.GetRandomId();
        var sound = Phonemes.English.ay.Abstraction;

        Observation[] observations =
        [
            Observation.Create(TestMeasures.BinaryMeasure, Binary.True),
            Observation.Create(TestMeasures.BinarySpeechSoundMeasure, sound, Binary.True),
            Observation.Create(TestMeasures.BinaryWordMeasure, word, Binary.False),
            Observation.Create(TestMeasures.BinarySentenceMeasure, sentence, Binary.True),
            Observation.Create(TestMeasures.BehaviorFrequencyMeasure, BehaviorFrequency.Developing),
            Observation.Create(TestMeasures.BehaviorFrequencySpeechSoundMeasure, sound, BehaviorFrequency.Achieved),
            Observation.Create(TestMeasures.BehaviorFrequencyWordMeasure, word, BehaviorFrequency.Emerging),
            Observation.Create(TestMeasures.BehaviorFrequencySentenceMeasure, sentence, BehaviorFrequency.Never),
            Observation.Create(TestMeasures.CountMeasure, (Count)42uL),
            Observation.Create(TestMeasures.AmountMeasure, (Amount)42.123m),
            Observation.Create(TestMeasures.SpeechClarityMeasure, SpeechClarity.Clear),
            Observation.Create(TestMeasures.SpeechClaritySpeechSoundMeasure, sound, SpeechClarity.Developing),
            Observation.Create(TestMeasures.SpeechClarityWordMeasure, word, SpeechClarity.Unclear),
            Observation.Create(TestMeasures.SpeechClaritySentenceMeasure, sentence, SpeechClarity.Clear),
            Observation.Create(TestMeasures.CompletenessMeasure, Completeness.Developing),
            Observation.Create(TestMeasures.CompletenessSpeechSoundMeasure, sound, Completeness.Partial),
            Observation.Create(TestMeasures.CompletenessWordMeasure, word, Completeness.Complete),
            Observation.Create(TestMeasures.CompletenessSentenceMeasure, sentence, Completeness.Developing),
        ];

        foreach (var observation in observations)
        {
            AssertJson.Roundtrip(observation, LanguageJson.Observation);
        }
    }

    [Fact]
    public void JsonRoundtrip_AllVariants_Historic()
    {
        var tp = new FakeTimeProvider(new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero));
        var madeAt = tp.GetUtcNow().AddDays(-3);
        var word = WordId.GetRandomId();
        var sentence = SentenceId.GetRandomId();
        var sound = Phonemes.English.ay.Abstraction;

        Observation[] observations =
        [
            Observation.CreateHistorical(TestMeasures.BinaryMeasure, Binary.True, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.BinarySpeechSoundMeasure, sound, Binary.True, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.BinaryWordMeasure, word, Binary.False, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.BinarySentenceMeasure, sentence, Binary.True, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.BehaviorFrequencyMeasure, BehaviorFrequency.Developing, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.BehaviorFrequencySpeechSoundMeasure, sound, BehaviorFrequency.Achieved, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.BehaviorFrequencyWordMeasure, word, BehaviorFrequency.Emerging, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.BehaviorFrequencySentenceMeasure, sentence, BehaviorFrequency.Never, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.CountMeasure, (Count)42uL, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.AmountMeasure, (Amount)42.123m, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.SpeechClarityMeasure, SpeechClarity.Clear, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.SpeechClaritySpeechSoundMeasure, sound, SpeechClarity.Developing, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.SpeechClarityWordMeasure, word, SpeechClarity.Unclear, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.SpeechClaritySentenceMeasure, sentence, SpeechClarity.Clear, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.CompletenessMeasure, Completeness.Developing, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.CompletenessSpeechSoundMeasure, sound, Completeness.Partial, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.CompletenessWordMeasure, word, Completeness.Complete, madeAt, tp),
            Observation.CreateHistorical(TestMeasures.CompletenessSentenceMeasure, sentence, Completeness.Developing, madeAt, tp),
        ];

        foreach (var observation in observations)
        {
            Assert.True(observation.Recorded.HasValue);
            AssertJson.Roundtrip(observation, LanguageJson.Observation);
        }
    }

    [Fact]
    public void JsonRoundtrip_Polymorphic_ResolvesBackToConcreteType_AllVariants()
    {
        var word = WordId.GetRandomId();
        var sentence = SentenceId.GetRandomId();
        var sound = Phonemes.English.ay.Abstraction;

        (Observation Observation, Type ExpectedType)[] cases =
        [
            (Observation.Create(TestMeasures.BinaryMeasure, Binary.True), typeof(Observation<Binary>)),
            (Observation.Create(TestMeasures.BinarySpeechSoundMeasure, sound, Binary.True), typeof(Observation<Binary, SpeechSound>)),
            (Observation.Create(TestMeasures.BinaryWordMeasure, word, Binary.False), typeof(Observation<Binary, WordId>)),
            (Observation.Create(TestMeasures.BinarySentenceMeasure, sentence, Binary.True), typeof(Observation<Binary, SentenceId>)),
            (Observation.Create(TestMeasures.BehaviorFrequencyMeasure, BehaviorFrequency.Developing), typeof(Observation<BehaviorFrequency>)),
            (Observation.Create(TestMeasures.BehaviorFrequencySpeechSoundMeasure, sound, BehaviorFrequency.Achieved), typeof(Observation<BehaviorFrequency, SpeechSound>)),
            (Observation.Create(TestMeasures.BehaviorFrequencyWordMeasure, word, BehaviorFrequency.Emerging), typeof(Observation<BehaviorFrequency, WordId>)),
            (Observation.Create(TestMeasures.BehaviorFrequencySentenceMeasure, sentence, BehaviorFrequency.Never), typeof(Observation<BehaviorFrequency, SentenceId>)),
            (Observation.Create(TestMeasures.CountMeasure, (Count)42uL), typeof(Observation<Count>)),
            (Observation.Create(TestMeasures.AmountMeasure, (Amount)42.123m), typeof(Observation<Amount>)),
            (Observation.Create(TestMeasures.SpeechClarityMeasure, SpeechClarity.Clear), typeof(Observation<SpeechClarity>)),
            (Observation.Create(TestMeasures.SpeechClaritySpeechSoundMeasure, sound, SpeechClarity.Developing), typeof(Observation<SpeechClarity, SpeechSound>)),
            (Observation.Create(TestMeasures.SpeechClarityWordMeasure, word, SpeechClarity.Unclear), typeof(Observation<SpeechClarity, WordId>)),
            (Observation.Create(TestMeasures.SpeechClaritySentenceMeasure, sentence, SpeechClarity.Clear), typeof(Observation<SpeechClarity, SentenceId>)),
            (Observation.Create(TestMeasures.CompletenessMeasure, Completeness.Developing), typeof(Observation<Completeness>)),
            (Observation.Create(TestMeasures.CompletenessSpeechSoundMeasure, sound, Completeness.Partial), typeof(Observation<Completeness, SpeechSound>)),
            (Observation.Create(TestMeasures.CompletenessWordMeasure, word, Completeness.Complete), typeof(Observation<Completeness, WordId>)),
            (Observation.Create(TestMeasures.CompletenessSentenceMeasure, sentence, Completeness.Developing), typeof(Observation<Completeness, SentenceId>)),
        ];

        foreach (var (observation, expected) in cases)
        {
            var json = JsonSerializer.Serialize(observation, LanguageJson.Observation);
            var deserialized = JsonSerializer.Deserialize(json, LanguageJson.Observation);
            Assert.NotNull(deserialized);
            Assert.IsType(expected, deserialized);
            Assert.Equal(observation, deserialized);
        }
    }
}

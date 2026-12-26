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
    public void JsonSmokeTest_Param_Concrete()
    {
        // Arrange
        const string expected = /*lang=json,strict*/ """{"i":3840829473618409,"t":1733011200000,"m":203189995833,"p":"e\u026A","v":90}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var observation = new Observation<BehaviorFrequency, SpeechSound>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BehaviorFrequencySpeechSoundMeasure.Id,
            Phonemes.English.ay.Abstraction,
            BehaviorFrequency.Achieved,
            timeProvider);

        // Act
        var info = LanguageJson.Options.GetTypeInfo<Observation<BehaviorFrequency, SpeechSound>>();
        var json = JsonSerializer.Serialize(observation, info);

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
            TestMeasures.BehaviorFrequencySpeechSoundMeasure.Id,
            Phonemes.English.ay.Abstraction,
            BehaviorFrequency.Achieved,
            timeProvider);

        // Act
        var json = JsonSerializer.Serialize(observation, LanguageJson.Options.GetTypeInfo<IObservation>());

        // Assert
        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonInterfaceToConcreteRoundtrip_Param()
    {
        // Arrange
        var observation = Observation.Create(TestMeasures.BinarySpeechSoundMeasure, Phonemes.English.ay.Abstraction, Binary.True);

        // Act
        var json = JsonSerializer.Serialize(observation, LanguageJson.Options.GetTypeInfo<IObservation>());
        var deserialized = JsonSerializer.Deserialize(
            json, LanguageJson.Options.GetTypeInfo<Observation<Binary, SpeechSound>>());

        // Assert
        Assert.Equal(observation, deserialized);
    }
}

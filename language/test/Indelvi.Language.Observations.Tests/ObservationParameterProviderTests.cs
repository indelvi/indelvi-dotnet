// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Indelvi.Observations;
using Indelvi.Speech;

namespace Indelvi.Language;

public class ObservationParameterProviderTests
{
    [Fact]
    public void GetIntegerId_ReturnsValue_WordId()
    {
        var value = ObservationParameterProvider<WordId>.Default.GetIntegerId(WordId.GetRandomId());
        Assert.True(value <= IObservationParameter.MaxIntegerId);
    }

    [Fact]
    public void GetIntegerId_ReturnsValue_SentenceId()
    {
        var value = ObservationParameterProvider<SentenceId>.Default.GetIntegerId(SentenceId.GetRandomId());
        Assert.True(value <= IObservationParameter.MaxIntegerId);
    }

    [Fact]
    public void GetIntegerId_ReturnsValue_WordMeaningId()
    {
        var value = ObservationParameterProvider<WordMeaningId>.Default.GetIntegerId(WordMeaningId.GetRandomId());
        Assert.True(value <= IObservationParameter.MaxIntegerId);
    }

    [Fact]
    public void GetIntegerId_ReturnsValue_SentenceMeaningId()
    {
        var value = ObservationParameterProvider<SentenceMeaningId>.Default.GetIntegerId(SentenceMeaningId.GetRandomId());
        Assert.True(value <= IObservationParameter.MaxIntegerId);
    }

    [Fact]
    public void GetTextId_ReturnsValue_SpeechSound()
    {
        var value = ObservationParameterProvider<SpeechSound>.Default.GetTextId(SpeechSound.CloseMidFrontUnroundedVowel);
        Assert.True(value.Length >= IObservationParameter.MinTextLength);
        Assert.True(value.Length <= IObservationParameter.MaxTextLength);
    }

    [Fact]
    public void A_parameter_of_the_other_kind_throws_a_mismatch()
    {
        _ = Assert.Throws<ParameterTypeMismatchException>(
            () => { _ = ObservationParameterProvider<WordId>.Default.GetTextId(WordId.GetRandomId()).Length; });
        _ = Assert.Throws<ParameterTypeMismatchException>(
            () => ObservationParameterProvider<SpeechSound>.Default.GetIntegerId(SpeechSound.CloseMidFrontUnroundedVowel));
    }

    // An uninitialized identifier would be written as zero, which its converter refuses to read back.
    [Fact]
    public void An_observation_refuses_an_uninitialized_identifier()
    {
        Refuses<WordId>();
        Refuses<SentenceId>();
        Refuses<ChecklistItemId>();
        Refuses<WordMeaningId>();
        Refuses<SentenceMeaningId>();
        Refuses<SpeechSound>();

        static void Refuses<TParam>()
            where TParam : struct, IEquatable<TParam>
        {
            var measure = new Measure<Binary, TParam>(
                new Uri("https://example.test/measures/said"), MeasurementLevel.Nominal, "Said", "[subject] says it");

            _ = Assert.Throws<ArgumentException>("parameter", () => measure.CreateObservation(default, true));
            _ = Assert.Throws<ArgumentException>("parameter", () =>
                Observation.CreateHistorical(measure, default, true, Observation.MinimumObservationTime));
        }
    }
}

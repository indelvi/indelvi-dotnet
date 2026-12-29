// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Indelvi.Observations;
using Indelvi.Speech;

namespace Indelvi.Elements;

public class ObservationParameterExtensionsTests
{
    [Theory]
    [InlineData(LanguageIds.MinIdValue)]
    [InlineData(LanguageIds.MaxIdValue)]
    public void GetIntegerId_ReturnsTheNumberOfTheIdentifier(ulong number)
    {
        Assert.InRange(number, 1ul, IObservationParameter.MaxIntegerId);

        AssertIntegerId(new WordId(number), number);
        AssertIntegerId(new WordMeaningId(number), number);
        AssertIntegerId(new SentenceId(number), number);
        AssertIntegerId(new SentenceMeaningId(number), number);
        AssertIntegerId(new ChecklistItemId(number), number);
    }

    [Fact]
    public void GetTextId_ReturnsTheTextOfTheSound()
    {
        var sound = SpeechSound.CloseMidFrontUnroundedVowel;
        Assert.Equal(MeasurementParameterType.Text, sound.GetParameterType());
        var value = sound.GetTextId();

        Assert.Equal(sound.ToString(), value);
        Assert.InRange(value.Length, IObservationParameter.MinTextLength, IObservationParameter.MaxTextLength);
    }

    [Fact]
    public void UninitializedWordIdReportsIntegerButHasNoIdentifier()
    {
        var word = default(WordId);
        Assert.Equal(MeasurementParameterType.Integer, word.GetParameterType());
        _ = Assert.Throws<ParameterTypeMismatchException>(() => word.GetIntegerId());
    }

    [Fact]
    public void EmptySpeechSoundReportsTextButHasNoIdentifier()
    {
        var sound = SpeechSound.Empty;
        Assert.Equal(MeasurementParameterType.Text, sound.GetParameterType());
        _ = Assert.Throws<ParameterTypeMismatchException>(() => { _ = sound.GetTextId().Length; });
    }

    [Fact]
    public void A_parameter_of_the_other_kind_throws_a_mismatch()
    {
        _ = Assert.Throws<ParameterTypeMismatchException>(
            () => { _ = WordId.GetRandomId().GetTextId().Length; });
        _ = Assert.Throws<ParameterTypeMismatchException>(
            () => SpeechSound.CloseMidFrontUnroundedVowel.GetIntegerId());
    }

    private static void AssertIntegerId<TParam>(TParam parameter, ulong number)
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        Assert.Equal(MeasurementParameterType.Integer, parameter.ParameterType);
        Assert.Equal(number, ObservationParameterExtensions.GetIntegerId(parameter));
    }

    // An uninitialized identifier cannot be written as JSON, so an observation must not hold one.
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

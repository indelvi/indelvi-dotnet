// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Indelvi.Observations;

namespace Indelvi.Speech;

public sealed class SpeechSoundObservationParameterTests
{
    [Fact]
    public void GetTextId_IsTheTextOfTheSound()
    {
        foreach (var sound in SpeechSound.Consonants.Concat(SpeechSound.Vowels))
        {
            IObservationParameter parameter = sound;

            Assert.Equal(MeasurementParameterType.Text, parameter.ParameterType);
            Assert.Equal(sound.ToString(), parameter.GetTextId().ToString());
        }
    }

    [Fact]
    public void GetTextId_OfAnEmptySound_IsRejected()
    {
        IObservationParameter parameter = SpeechSymbolSequence.ParseInvariant("ˈ").GetInitialSound();

        Assert.Equal(SpeechSound.Empty, parameter);
        _ = Assert.Throws<ParameterTypeMismatchException>(() => { _ = parameter.GetTextId().Length; });
    }

    [Fact]
    public void GetIntegerId_IsRejected()
    {
        IObservationParameter parameter = SpeechSound.VoicedBilabialPlosive;

        _ = Assert.Throws<ParameterTypeMismatchException>(() => parameter.GetIntegerId());
    }
}

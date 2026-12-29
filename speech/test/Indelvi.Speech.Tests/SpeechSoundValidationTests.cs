// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

public sealed class SpeechSoundValidationTests
{
    [Fact]
    public void IsValidValue_EmptySequence_ReturnsFalse()
    {
        Assert.False(SpeechSound.IsValidValue(default));
    }

    [Fact]
    public void IsValidValue_SingleSymbol_ReturnsTrue()
    {
        var seq = SpeechSymbolSequence.ParseInvariant("a");
        Assert.True(SpeechSound.IsValidValue(seq));
    }

    [Fact]
    public void IsValidValue_MaxLengthSequence_ReturnsTrue()
    {
        var seq = SpeechSymbolSequence.ParseInvariant(new string('a', SpeechSound.MaxLength));
        Assert.Equal(SpeechSound.MaxLength, seq.Length);
        Assert.True(SpeechSound.IsValidValue(seq));
    }

    [Fact]
    public void IsValidValue_LongerThanMax_ReturnsFalse()
    {
        var seq = SpeechSymbolSequence.ParseInvariant(new string('a', SpeechSound.MaxLength + 1));
        Assert.False(SpeechSound.IsValidValue(seq));
    }

    [Fact]
    public void Ctor_AcceptsSequenceOfMaxLength()
    {
        var seq = SpeechSymbolSequence.ParseInvariant(new string('a', SpeechSound.MaxLength));
        var sound = new SpeechSound(seq);
        Assert.Equal(SpeechSound.MaxLength, sound.Length);
    }

    [Fact]
    public void Ctor_RejectsSequenceLongerThanMax()
    {
        var seq = SpeechSymbolSequence.ParseInvariant(new string('a', SpeechSound.MaxLength + 1));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SpeechSound(seq));
    }

    [Fact]
    public void TryParse_AcceptsMaxLengthSymbolsHoweverTheyAreWritten()
    {
        var split = string.Concat(Enumerable.Repeat("c\u0327", SpeechSound.MaxLength));

        Assert.True(SpeechSound.TryParse(split, CultureInfo.InvariantCulture, out var sound));
        Assert.Equal(new string('\u00E7', SpeechSound.MaxLength), sound.ToString());
        Assert.False(SpeechSound.TryParse(split + "c\u0327", CultureInfo.InvariantCulture, out _));
        Assert.False(SpeechSound.TryParse(new string('a', SpeechSound.MaxLength + 1), CultureInfo.InvariantCulture, out _));
        Assert.False(SpeechSound.TryParse(new string('a', 100), CultureInfo.InvariantCulture, out _));
    }

    [Fact]
    public void Ctor_RejectsEmptySequence()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SpeechSound(default));
    }

    [Fact]
    public void AnUninitializedSymbolIsNotASound()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>("value", () => SpeechSound.FromSymbol(default));
        _ = Assert.Throws<ArgumentOutOfRangeException>("value", () => (SpeechSound)default(SpeechSymbol));

        SpeechSymbolSequence[] sequences =
        [
            [default],
            [SpeechSymbol.VoicelessVelarPlosive, default],
            [default, SpeechSymbol.VoicelessVelarPlosive]
        ];
        foreach (var sequence in sequences)
        {
            Assert.False(SpeechSound.IsValidValue(sequence));
            _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SpeechSound(sequence));
        }
    }

    [Fact]
    public void EverySymbolConvertsToASound()
    {
        Assert.Equal("g", SpeechSound.FromSymbol(SpeechSymbol.VoicedVelarPlosiveAlt).ToString());

        foreach (var value in SpeechSymbol.StrictIpa)
        {
            var symbol = new SpeechSymbol((char)value);

            var sound = SpeechSound.FromSymbol(symbol);
            Assert.Equal(symbol.ToString(), sound.ToString());
            Assert.Equal(sound, (SpeechSound)symbol);
            SpeechSymbolSequence symbols = sound;
            Assert.Equal(symbol, symbols[0]);
        }
    }
}

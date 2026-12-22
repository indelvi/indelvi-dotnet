// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;

namespace Indelvi.Speech;

public sealed class SpeechSymbolTests
{
    [Fact]
    public void MaxSerializedByteLength_ShouldFitAllStrictIpaSymbols()
    {
        foreach (var symbol in SpeechSymbol.StrictIpa)
        {
            Assert.True(Encoding.UTF8.GetByteCount([(char)symbol]) <= SpeechSymbol.MaxSerializedByteLength);
        }
    }

    [Theory]
    [MemberData(nameof(Consonants))]
    public void Consonants_IsStrictIpaSymbol(char symbol)
    {
        Assert.True(SpeechSymbol.IsStrictIpaSymbol(symbol));
    }

    [Theory]
    [MemberData(nameof(Vowels))]
    public void Vowels_IsStrictIpaSymbol(char symbol)
    {
        Assert.True(SpeechSymbol.IsStrictIpaSymbol(symbol));
    }

    [Theory]
    [MemberData(nameof(Diacritics))]
    public void Diacritics_IsStrictIpaSymbol(char symbol)
    {
        Assert.True(SpeechSymbol.IsStrictIpaSymbol(symbol));
    }

    [Theory]
    [MemberData(nameof(Suprasegmentals))]
    public void Suprasegmentals_IsStrictIpaSymbol(char symbol)
    {
        Assert.True(SpeechSymbol.IsStrictIpaSymbol(symbol));
    }

    [Theory]
    [MemberData(nameof(OtherSymbols))]
    public void OtherSymbols_IsStrictIpaSymbol(char symbol)
    {
        Assert.True(SpeechSymbol.IsStrictIpaSymbol(symbol));
    }

    [Fact]
    public void NoConsonantIsBothPulmonicAndNonPulmonic()
    {
        Assert.Empty(SpeechSymbol.PulmonicConsonants.Intersect(SpeechSymbol.NonPulmonicConsonants));
    }

    [Fact]
    public void TheUvularImplosiveIsANonPulmonicUvularConsonant()
    {
        var implosive = SpeechSymbol.VoicedUvularImplosive.Value;

        Assert.Contains(implosive, SpeechSymbol.NonPulmonicConsonants);
        Assert.Contains(implosive, SpeechSymbol.UvularConsonants);
        Assert.Contains(implosive, SpeechSymbol.Consonants);
        Assert.DoesNotContain(implosive, SpeechSymbol.PulmonicConsonants);
    }

    public static TheoryData<char> Consonants => [.. SpeechSymbol.Consonants.Select(c => (char)c)];

    public static TheoryData<char> Vowels => [.. SpeechSymbol.Vowels.Select(c => (char)c)];

    public static TheoryData<char> Diacritics => [.. SpeechSymbol.Diacritics.Select(c => (char)c)];

    public static TheoryData<char> Suprasegmentals => [.. SpeechSymbol.Suprasegmentals.Select(c => (char)c)];

    public static TheoryData<char> OtherSymbols => [.. SpeechSymbol.OtherSymbols.Select(c => (char)c)];
}

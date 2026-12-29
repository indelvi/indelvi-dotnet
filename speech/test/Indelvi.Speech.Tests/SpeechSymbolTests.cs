// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;

namespace Indelvi.Speech;

public sealed class SpeechSymbolTests
{
    [Fact]
    public void SymbolsRequireExplicitConversionsToPrimitives()
    {
        Assert.DoesNotContain(typeof(SpeechSymbol).GetMethods(), static method => method.Name == "op_Implicit");

        foreach (var code in SpeechSymbol.StrictIpa)
        {
            var symbol = new SpeechSymbol((char)code);
            Assert.True(symbol.IsInitialized);
            Assert.True(symbol.TryGetValue(out var character));
            Assert.Equal((char)code, character);
            Assert.Equal(character, symbol.Value);
            Assert.Equal(character, (char)symbol);
            Assert.Equal((int)code, (int)symbol);
            Assert.Equal(code, (uint)symbol);
            Assert.Equal((int)code, symbol.ToInt32());
            Assert.Equal(code, symbol.ToUInt32());
            Assert.Equal(character.ToString(), $"{symbol}");
        }
    }

    [Fact]
    public void AnUninitializedSymbolCanBeDisplayedButCannotBeConverted()
    {
        var symbol = default(SpeechSymbol);
        AssertValueText.Uninitialized<SpeechSymbol>();
        Assert.False(symbol.IsInitialized);
        Assert.False(symbol.TryGetValue(out var character));
        Assert.Equal('\0', character);
        Assert.Equal('\0', symbol.Value);
        _ = Assert.Throws<InvalidOperationException>(() => (char)symbol);
        _ = Assert.Throws<InvalidOperationException>(() => (int)symbol);
        _ = Assert.Throws<InvalidOperationException>(() => (uint)symbol);
        _ = Assert.Throws<InvalidOperationException>(() => symbol.ToInt32());
        _ = Assert.Throws<InvalidOperationException>(() => symbol.ToUInt32());
    }

    [Fact]
    public void InitializedAlternativesKeepTheirCharacterEvenWhenStorageRejectsThem()
    {
        var symbol = SpeechSymbol.VoicedVelarPlosiveAlt;
        Assert.True(symbol.IsInitialized);
        Assert.True(symbol.TryGetValue(out var character));
        Assert.Equal('g', character);
        Assert.Equal('g', (char)symbol);
        Assert.Equal("g", symbol.ToStringInvariant());
        Assert.False(SpeechStorage.CanRoundTripText(symbol));
    }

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
    public void RecognizedSymbolsIncludeStrictAndAlternativeEncodings()
    {
        Assert.Same(SpeechSymbol.ValidIpa, SpeechSymbol.AlternativeIpa);
        Assert.Empty(SpeechSymbol.StrictIpa.Intersect(SpeechSymbol.AlternativeIpa));
        Assert.True(SpeechSymbol.RecognizedIpa.SetEquals(SpeechSymbol.StrictIpa.Union(SpeechSymbol.AlternativeIpa)));
        Assert.Contains('k', SpeechSymbol.StrictIpa);
        Assert.Contains('g', SpeechSymbol.AlternativeIpa);
        Assert.True(SpeechSymbol.AllRecognizedIpa("kg"));
        Assert.False(SpeechSymbol.AllStrictIpa("kg"));
        Assert.False(SpeechSymbol.AllRecognizedIpa("k?"));
        Assert.False(SpeechSymbol.TryCreate('g', out _));
    }

    [Fact]
    public void ASpanIsClassifiedAsItsCharactersAre()
    {
        for (var value = 0; value <= char.MaxValue; value++)
        {
            var c = (char)value;

            Assert.Equal(SpeechSymbol.IsStrictIpaSymbol(c), SpeechSymbol.AllStrictIpa(['k', c]));
            Assert.Equal(SpeechSymbol.IsValidIpaSymbol(c), SpeechSymbol.AllValidIpa(['k', c]));
            Assert.Equal(SpeechSymbol.IsValidIpaSymbol(c), SpeechSymbol.IsRecognizedIpaSymbol(c));
            Assert.Equal(SpeechSymbol.RecognizedIpa.Contains(c), SpeechSymbol.AllRecognizedIpa(['k', c]));
            Assert.Equal(SpeechSymbol.IsConsonantOrVowel(c), SpeechSymbol.AllConsonantOrVowel(['k', c]));
            Assert.Equal(!SpeechSymbol.IsConsonantOrVowel(c), SpeechSymbol.NoneConsonantOrVowel(['\u02C8', c]));
        }

        SpeechSymbol[] marks = [SpeechSymbol.PrimaryStress, SpeechSymbol.Long];

        Assert.False(SpeechSymbol.AllConsonantOrVowel(marks));
        Assert.True(SpeechSymbol.NoneConsonantOrVowel(marks));
        Assert.True(SpeechSymbol.AllConsonantOrVowel(ReadOnlySpan<char>.Empty));
        Assert.True(SpeechSymbol.NoneConsonantOrVowel(ReadOnlySpan<char>.Empty));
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

    // Applications store values computed from this hash, so it must not change.
    [Fact]
    public void GetRepeatableHashCode_IsPinned()
    {
        Assert.Equal(11980381120319634044ul, SpeechSymbol.VoicelessVelarPlosive.GetRepeatableHashCode());
    }

    [Fact]
    public void EachSetHoldsItsSymbols()
    {
        AssertHolds(
            "\u0067\u0300\u0301\u0302\u0304\u030A\u030B\u030C\u030F\u035C\u1DC4\u1DC5\u1DC6\u1DC7" +
            "\u1DC8\u1DC9",
            SpeechSymbol.ValidIpa);
        AssertHolds("bmpɸʙβ", SpeechSymbol.BilabialConsonants);
        AssertHolds("fvɱʋⱱ", SpeechSymbol.LabiodentalConsonants);
        AssertHolds("ðθ", SpeechSymbol.DentalConsonants);
        AssertHolds("dlnrstzɬɮɹɾ", SpeechSymbol.AlveolarConsonants);
        AssertHolds("ʃʒ", SpeechSymbol.PostalveolarConsonants);
        AssertHolds("ɖɭɳɻɽʂʈʐ", SpeechSymbol.RetroflexConsonants);
        AssertHolds("cjçɕɟɲʎʑʝ", SpeechSymbol.PalatalConsonants);
        AssertHolds("kxŋɡɣɰʟ", SpeechSymbol.VelarConsonants);
        AssertHolds("qɢɴʀʁʛχ", SpeechSymbol.UvularConsonants);
        AssertHolds("ħʕ", SpeechSymbol.PharyngealConsonants);
        AssertHolds("hɦʔ", SpeechSymbol.GlottalConsonants);
        AssertHolds("ǀǁǂǃʘ", SpeechSymbol.ClicksConsonants);
        AssertHolds("ɓɗɠʄʛ", SpeechSymbol.VoicedImplosivesConsonants);
        AssertHolds("wɕɥɧɺʍʑʜʡʢ", SpeechSymbol.OtherConsonants);
        AssertHolds("aeiyæøœɛɪɶʏ", SpeechSymbol.FrontVowels);
        AssertHolds("ɐɘəɜɞɨɵʉ", SpeechSymbol.CentralVowels);
        AssertHolds("ouɑɒɔɤɯʊʌ", SpeechSymbol.BackVowels);
        AssertHolds(
            "\u02B0\u02B2\u02B7\u02DE\u02E0\u02E1\u02E4\u0303\u0308\u0318\u0319\u031A\u031C\u031D" +
            "\u031E\u031F\u0320\u0324\u0325\u0329\u032A\u032C\u032F\u0330\u0334\u0339\u033A\u033B" +
            "\u033C\u033D\u207F",
            SpeechSymbol.Diacritics);
        AssertHolds(
            "\u002E\u007C\u02C8\u02CC\u02D0\u02D1\u02E5\u02E6\u02E7\u02E8\u02E9\u0306\u2016\u203F" +
            "\u2191\u2193\u2197\u2198\uA71B\uA71C",
            SpeechSymbol.Suprasegmentals);
        AssertHolds(
            "\u0077\u0255\u0265\u0267\u027A\u028D\u0291\u029C\u02A1\u02A2\u0361",
            SpeechSymbol.OtherSymbols);

        static void AssertHolds(string expected, IReadOnlySet<uint> symbols)
        {
            Assert.Equal(expected, string.Concat(symbols.Order().Select(symbol => (char)symbol)));
        }
    }

    public static TheoryData<char> Consonants => [.. SpeechSymbol.Consonants.Select(c => (char)c)];

    public static TheoryData<char> Vowels => [.. SpeechSymbol.Vowels.Select(c => (char)c)];

    public static TheoryData<char> Diacritics => [.. SpeechSymbol.Diacritics.Select(c => (char)c)];

    public static TheoryData<char> Suprasegmentals => [.. SpeechSymbol.Suprasegmentals.Select(c => (char)c)];

    public static TheoryData<char> OtherSymbols => [.. SpeechSymbol.OtherSymbols.Select(c => (char)c)];
}

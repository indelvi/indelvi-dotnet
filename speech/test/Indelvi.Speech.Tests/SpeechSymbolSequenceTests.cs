// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Speech;

public sealed class SpeechSymbolSequenceTests
{
    [Fact]
    public void ImplicitSequenceConversionsPreserveSymbolsAndCopySpanInputs()
    {
        Span<SpeechSymbol> buffer = [SpeechSymbol.VoicelessVelarPlosive, SpeechSymbol.WordBreak];
        ReadOnlySpan<SpeechSymbol> source = buffer;
        SpeechSymbolSequence fromSpan = buffer;
        SpeechSymbolSequence fromReadOnlySpan = source;
        buffer.Clear();
        Assert.Equal("k ", fromSpan.ToString());
        Assert.Equal(fromSpan, fromReadOnlySpan);

        SpeechSymbolSequence sound = SpeechSound.VoicelessVelarPlosive;
        SpeechSymbolSequence empty = SpeechSound.Empty;
        Assert.Equal("k", sound.ToString());
        Assert.True(empty.IsEmpty);
    }

    [Theory]
    [InlineData("ˈeəɹəplˌeɪn", false, "eə")]
    [InlineData("lˈɒlɪpˌɒp", true, "l")]
    [InlineData("dɹˈɪŋkɪŋ", true, "d")]
    [InlineData("mˈɒp", true, "m")]
    [InlineData("təmˈɑːtəʊ", true, "t")]
    [InlineData("ɹˈæbɪt", true, "ɹ")]
    [InlineData("ˌæftɜ˞ˈnun", true, "ˌæ")]
    [InlineData("ˈɑːnsɐ", true, "ˈɑː")]
    [InlineData("ˌæftɜ˞ˈnun", false, "æ")]
    [InlineData("ˈɑːnsɐ", false, "ɑː")]
    [InlineData("flˈæɡ", false, "f")]
    [InlineData("ˈdɹɪŋkɪŋ", false, "d")]
    [InlineData("ˈdɹɪŋkɪŋ", true, "ˈd")]
    [InlineData("ɡlˈɑːs", true, "ɡ")]
    [InlineData("θɹˈəʊɪŋ", true, "θ")]
    [InlineData("tʃˈiːz", true, "tʃ")]
    [InlineData("ʃˈɒpɪŋ", true, "ʃ")]
    [InlineData("ɜ˞ˈaʊnd", true, "ɜ˞")]
    [InlineData("ˈɬædɜ˞", false, "ɬ")]
    [InlineData("ˈɬædɜ˞", true, "ˈɬ")]
    public void GetInitialSound(string sequence, bool includeInitialStressMarkers, string expected)
    {
        var transcription = SpeechSymbolSequence.ParseInvariant(sequence);
        var expectedSound = SpeechSound.ParseInvariant(expected);
        var initialSound = transcription.GetInitialSound(includeInitialStressMarkers);
        Assert.Equal(expectedSound, initialSound);
    }

    [Theory]
    [InlineData("dʒˈʌmp", false, "dʒ")]
    [InlineData("ˈdʒəmp", false, "dʒ")]
    [InlineData("ˈdʒəmp", true, "ˈdʒ")]
    [InlineData("d\u0361ʒʌmp", false, "d\u0361ʒ")]
    [InlineData("t\u0361ʃiːz", false, "t\u0361ʃ")]
    [InlineData("ˈt\u0361ʃiːz", true, "ˈt\u0361ʃ")]
    [InlineData("t\u0361ʃʰiːz", false, "t\u0361ʃʰ")]
    [InlineData("t\u0361su", false, "t\u0361s")]
    [InlineData("t\u032A\u0361s\u032Au", false, "t\u032A\u0361s\u032A")]
    [InlineData("p\u0361fɛɐt", false, "p\u0361f")]
    public void GetInitialSound_OfAnAffricate_IsBothConsonants(
        string sequence, bool includeInitialStressMarkers, string expected)
    {
        var initialSound = SpeechSymbolSequence.ParseInvariant(sequence).GetInitialSound(includeInitialStressMarkers);

        Assert.Equal(SpeechSound.ParseInvariant(expected), initialSound);
    }

    [Fact]
    public void GetInitialSound_OfAnAffricateWithATieBarBelow_IsBothConsonants()
    {
        // The parser does not accept this tie bar, so the sequence is built from symbols.
        SpeechSymbolSequence sequence =
        [
            SpeechSymbol.VoicelessAlveolarPlosive,
            SpeechSymbol.TieBarBelow,
            SpeechSymbol.VoicelessPostalveolarFricative,
            SpeechSymbol.CloseFrontUnrounded,
        ];

        SpeechSymbolSequence initialSound = sequence.GetInitialSound();

        Assert.Equal(sequence[..3], initialSound);
    }

    // Only the named symbol gives the keyboard letter g, because the parser and the constructor refuse it.
    [Theory]
    [InlineData("ga", "g")]
    [InlineData("ˈgɹa", "g")]
    [InlineData("gʰa", "gʰ")]
    [InlineData("g\u0361ba", "g\u0361b")]
    [InlineData("n\u0361ga", "n\u0361g")]
    [InlineData("ng", "n")]
    [InlineData("ag", "a")]
    public void GetInitialSound_TreatsTheKeyboardLetterAsAConsonant(string symbols, string expected)
    {
        var sequence = new SpeechSymbolSequence(symbols.Select(
            static c => c == 'g' ? SpeechSymbol.VoicedVelarPlosiveAlt : new SpeechSymbol(c)));

        var initialSound = sequence.GetInitialSound();

        Assert.Equal(expected, initialSound.ToString());
        Assert.Equal(expected is not ['a', ..], SpeechSound.IsConsonant(initialSound));
        Assert.Equal(expected is ['a', ..], SpeechSound.IsVowel(initialSound));
    }

    [Theory]
    [InlineData("dɹˈɛs", "d")]
    [InlineData("tsuː", "t")]
    [InlineData("dzeɪ", "d")]
    [InlineData("t\u0361ʃɹiː", "t\u0361ʃ")]
    [InlineData("tʃʒiː", "tʃ")]
    [InlineData("kpa", "k")]
    public void GetInitialSound_OfOtherConsonants_IsTheFirst(string sequence, string expected)
    {
        var initialSound = SpeechSymbolSequence.ParseInvariant(sequence).GetInitialSound();

        Assert.Equal(SpeechSound.ParseInvariant(expected), initialSound);
    }

    [Theory]
    [InlineData("k\u0361pa", "k\u0361p")]
    [InlineData("k\u0361p\u02B0a", "k\u0361p\u02B0")]
    [InlineData("\u0261\u0361bta", "\u0261\u0361b")]
    [InlineData("\u014B\u0361ma", "\u014B\u0361m")]
    [InlineData("m\u0361ba", "m\u0361b")]
    [InlineData("\u014B\u0361m\u0361\u0261\u0361ba", "\u014B\u0361m\u0361\u0261\u0361b")]
    [InlineData("k\u0361pt\u0361sa", "k\u0361p")]
    [InlineData("k\u0361\u0325p\u0325a", "k\u0361\u0325p\u0325")]
    [InlineData("a\u0361\u026At", "a\u0361\u026A")]
    public void GetInitialSound_OfTiedLetters_JoinsThem(string sequence, string expected)
    {
        var initialSound = SpeechSymbolSequence.ParseInvariant(sequence).GetInitialSound();

        Assert.Equal(SpeechSound.ParseInvariant(expected), initialSound);
    }

    [Theory]
    [InlineData("k\u0361", "k")]
    [InlineData("n\u0361a", "n")]
    [InlineData("a\u0361n", "a")]
    [InlineData("k\u0361\u02B0", "k\u02B0")]
    [InlineData("k\u0361\u0361p", "k")]
    [InlineData("k\u0361p\u0361a", "k\u0361p")]
    [InlineData("a\u0361\u026A\u0361\u0259", "a\u0361\u026A")]
    public void GetInitialSound_WithATieBarThatJoinsNothing_LeavesItOut(string sequence, string expected)
    {
        var initialSound = SpeechSymbolSequence.ParseInvariant(sequence).GetInitialSound();

        Assert.Equal(SpeechSound.ParseInvariant(expected), initialSound);
    }

    [Theory]
    [InlineData("aa\u02D0\u0303\u02E5\u02E6\u02E7\u02E8\u0361", "aa\u02D0\u0303\u02E5\u02E6\u02E7\u02E8")]
    [InlineData("aa\u02D0\u0303\u02E5\u02E6\u02E7\u0361\u02E8", "aa\u02D0\u0303\u02E5\u02E6\u02E7\u02E8")]
    [InlineData("k\u02B0\u02B7\u02B2\u0325\u0303\u02D0\u02BC\u0361a", "k\u02B0\u02B7\u02B2\u0325\u0303\u02D0\u02BC")]
    public void GetInitialSound_OfTheLongestSound_DoesNotCountATieBarThatItLeavesOut(string sequence, string expected)
    {
        var initialSound = SpeechSymbolSequence.ParseInvariant(sequence).GetInitialSound();

        Assert.Equal(SpeechSound.MaxLength, initialSound.Length);
        Assert.Equal(SpeechSound.ParseInvariant(expected), initialSound);
    }

    [Theory]
    [InlineData("aa\u02D0\u0303\u02E5\u02E6\u02E7\u02E8\u02E9")]
    [InlineData("aa\u02D0\u0303\u02E5\u02E6\u02E7\u02E8\u0361\u02E9")]
    [InlineData("k\u02B0\u02B7\u02B2\u0325\u0303\u02D0\u0361p")]
    [InlineData("k\u02B0\u02B7\u02B2\u0325\u0303\u02D0\u02BC\u0361p")]
    public void GetInitialSound_OfASoundThatIsTooLong_Throws(string sequence)
    {
        var symbols = SpeechSymbolSequence.ParseInvariant(sequence);

        _ = Assert.Throws<InvalidOperationException>(() => symbols.GetInitialSound());
    }

    [Fact]
    public void StressMarksAloneDoNotMakeAnInitialSound()
    {
        var stress = new string('ˈ', SpeechSound.MaxLength + 2);
        var marks = SpeechSymbolSequence.ParseInvariant(stress);
        var stressed = SpeechSymbolSequence.ParseInvariant(stress + "k");

        Assert.Equal(SpeechSound.Empty, marks.GetInitialSound(includeInitialStressMarkers: true));
        Assert.Equal(SpeechSound.VoicelessVelarPlosive, stressed.GetInitialSound());
        _ = Assert.Throws<InvalidOperationException>(() => stressed.GetInitialSound(includeInitialStressMarkers: true));
    }

    [Fact]
    public void GetInitialSound_JoinsEveryPairOfConsonantsThatATieBarJoins()
    {
        SpeechSymbol[] consonants = [.. SpeechSymbolSequence.ParseInvariant(
            string.Concat(SpeechSymbol.Consonants.Select(consonant => (char)consonant)))];

        foreach (var first in consonants)
        {
            foreach (var second in consonants)
            {
                SpeechSymbolSequence word = [first, SpeechSymbol.TieBar, second, SpeechSymbol.OpenFrontUnrounded];

                Assert.True(word[..3] == word.GetInitialSound(), $"{first} and {second}");
            }
        }
    }

    [Theory]
    [InlineData("k\u02BCa", "k\u02BC")]
    [InlineData("k\u02B7\u02BCa", "k\u02B7\u02BC")]
    [InlineData("t\u0361s\u02BCa", "t\u0361s\u02BC")]
    [InlineData("t\u0283\u02BCa", "t\u0283\u02BC")]
    [InlineData("a\u02BCk", "a")]
    public void GetInitialSound_OfAnEjective_KeepsItsMark(string sequence, string expected)
    {
        var initialSound = SpeechSymbolSequence.ParseInvariant(sequence).GetInitialSound();

        Assert.Equal(SpeechSound.ParseInvariant(expected), initialSound);
    }

    [Fact]
    public void GetInitialSound_WithAlternateMarks_KeepsThem()
    {
        // The parser does not accept these marks, so the sequences are built from symbols.
        SpeechSymbol[] marks =
        [
            SpeechSymbol.VoicelessAlt,
            SpeechSymbol.ExtraHighToneAlt,
            SpeechSymbol.HighToneAlt,
            SpeechSymbol.MidToneAlt,
            SpeechSymbol.LowToneAlt,
            SpeechSymbol.ExtraLowToneAlt,
            SpeechSymbol.Falling,
            SpeechSymbol.Rising,
            SpeechSymbol.HighRising,
            SpeechSymbol.LowRising,
            SpeechSymbol.LowFalling,
            SpeechSymbol.HighFalling,
            SpeechSymbol.RisingFalling,
            SpeechSymbol.FallingRising,
        ];

        foreach (var mark in marks)
        {
            SpeechSymbolSequence word =
            [
                SpeechSymbol.OpenFrontUnrounded,
                mark,
                SpeechSymbol.LaxCloseFrontUnrounded,
                SpeechSymbol.VoicedAlveolarNasal,
                mark,
                SpeechSymbol.OpenFrontUnrounded,
            ];

            Assert.Equal(word[..3], word.GetInitialSound());
            Assert.Equal(word[3..5], word[3..].GetInitialSound());
        }
    }

    [Fact]
    public void GetInitialSound_BeforeTheAlternateLetterG_StopsAtTheConsonant()
    {
        SpeechSymbolSequence sequence = [SpeechSymbol.OpenFrontUnrounded, SpeechSymbol.VoicedVelarPlosiveAlt];

        Assert.Equal(sequence[..1], sequence.GetInitialSound());
    }

    [Fact]
    public void AnUndefinedComparisonIsRejected()
    {
        const SpeechSymbolSequenceComparison comparison = (SpeechSymbolSequenceComparison)99;
        var word = SpeechSymbolSequence.ParseInvariant("k\u00E6t");

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => word.Equals("k", comparison));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => word.StartsWith("k", comparison));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => word.IndexOf("k", comparison));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => word.Contains("k", comparison));
    }

    [Fact]
    public void ASymbolIsFoundAtItsFirstAndLastPositions()
    {
        var word = SpeechSymbolSequence.ParseInvariant("t\u00E6kt");

        Assert.Equal(0, word.IndexOf(SpeechSymbol.VoicelessAlveolarPlosive));
        Assert.Equal(3, word.LastIndexOf(SpeechSymbol.VoicelessAlveolarPlosive));
        Assert.Equal(-1, word.IndexOf(SpeechSymbol.Long));
        Assert.True(word.StartsWith(SpeechSymbol.VoicelessAlveolarPlosive));
        Assert.False(default(SpeechSymbolSequence).StartsWith(SpeechSymbol.VoicelessAlveolarPlosive));
    }

    [Fact]
    public void Equals_WithNullText_IsFalse()
    {
        Assert.False(default(SpeechSymbolSequence).Equals((string?)null));
        Assert.False(SpeechSymbolSequence.ParseInvariant("k").Equals((string?)null));
        Assert.True(default(SpeechSymbolSequence).Equals(""));
    }

    [Fact]
    public void CanCastMemoryToChar()
    {
        var transcription = SpeechSymbolSequence.Parse("dɹˈɪŋkɪŋ", CultureInfo.InvariantCulture);
        var chars = transcription.AsCharSpan();
        Assert.Equal("dɹˈɪŋkɪŋ", new(chars));
    }

    [Theory]
    [InlineData("lˈɒlɪpˌɒp", "lˈɒlɪpˌɒp")]
    [InlineData("lɒlɪpˌɒp", "lˈɒlɪpˌɒp")]
    [InlineData("lˈɒlɪpˌɒp", "lɒlɪpˌɒp")]
    [InlineData("lˈɒlɪpˌɒp", "lɒlɪpɒp")]
    [InlineData("lɒlɪpɒp", "lˈɒlɪpˌɒp")]
    public void EqualsConsonantsAndVowels(string t1, string t2)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = t2.AsSpan();
        Assert.True(transcription1.Equals(transcription2, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Theory]
    [InlineData("lˈɒlɪpˌp", "lˈɒlɪpˌɒp")]
    [InlineData("lɒlɪpˌɒp", "lˈɒɪpˌɒp")]
    [InlineData("lˈɒlɪpˌɒp", "lɒlpˌɒp")]
    [InlineData("lˈɒlɪˌɒp", "lɒlɪpɒp")]
    [InlineData("lɒlɪpɒp", "lˈɒpˌɒp")]
    public void NotEqualsConsonantsAndVowels(string t1, string t2)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = t2.AsSpan();
        Assert.False(transcription1.Equals(transcription2, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Theory]
    [InlineData("hˈɛlɪkˌɒptɐ", "h", 0)]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɒptɐ", 7)]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒptɐ", 0)]
    [InlineData("hˈɛlɪkˌɒptɐ", "ˌ", 6)]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɐ", 10)]
    public void IndexOf(string t1, string t2, int expected)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = SpeechSymbolSequence.Parse(t2, CultureInfo.InvariantCulture);
        Assert.Equal(expected, transcription1.IndexOf(transcription2));
    }

    [Theory]
    [InlineData("hˈɛlɪkˌɒptɐ", "h", 0)]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɒptɐ", 7)]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒptɐ", 0)]
    [InlineData("hˈɛlɪkˌɒptɐ", "ˌ", 6)]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɐ", 10)]
    public void IndexOfCharSpan(string t1, string t2, int expected)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = t2.AsSpan();
        Assert.Equal(expected, transcription1.IndexOf(transcription2));
    }

    [Theory]
    [InlineData("hˈɛlɪkˌɒptɐ", "h")]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɒptɐ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒptɐ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "ˌ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɐ")]
    public void Contains(string t1, string t2)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = SpeechSymbolSequence.Parse(t2, CultureInfo.InvariantCulture);
        Assert.True(transcription1.Contains(transcription2));
    }

    [Theory]
    [InlineData("hˈɛlɪkˌɒptɐ", "h")]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɒptɐ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒptɐ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "ˌ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɐ")]
    public void ContainsExact(string t1, string t2)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = t2.AsSpan();
        Assert.True(transcription1.Contains(transcription2, SpeechSymbolSequenceComparison.Exact));
    }

    [Theory]
    [InlineData("hˈɛlɪkˌɒptɐ", "h")]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɒptɐ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hɛlɪkɒptɐ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "ɐ")]
    public void ContainsConsonantsAndVowels(string t1, string t2)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = SpeechSymbolSequence.Parse(t2, CultureInfo.InvariantCulture);
        Assert.True(transcription1.Contains(transcription2, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        var overlapping = SpeechSymbolSequence.ParseInvariant("ppɑ");
        var overlappingTarget = SpeechSymbolSequence.ParseInvariant("pɑ");
        Assert.Equal(1, overlapping.IndexOf(overlappingTarget.AsSpan(), SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.Equal(1, overlapping.IndexOf("pɑ".AsSpan(), SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Theory]
    [InlineData("hˈɛlɪkˌɒptɐ", "h")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪk")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒptɐ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈ")]
    public void StartsWith(string t1, string t2)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = SpeechSymbolSequence.Parse(t2, CultureInfo.InvariantCulture);
        Assert.True(transcription1.StartsWith(transcription2));
    }

    [Theory]
    [InlineData("hˈɛlɪkˌɒptɐ", "h")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪk")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒptɐ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈ")]
    public void StartsWithExact(string t1, string t2)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = t2.AsSpan();
        Assert.True(transcription1.StartsWith(transcription2, SpeechSymbolSequenceComparison.Exact));
    }

    [Theory]
    [InlineData("hˈɛlɪkˌɒptɐ", "h")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hɛlɪk")]
    [InlineData("hɛlɪkɒptɐ", "hˈɛlɪk")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈ")]
    public void StartsWithConsonantsAndVowels(string t1, string t2)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = SpeechSymbolSequence.Parse(t2, CultureInfo.InvariantCulture);
        Assert.True(transcription1.StartsWith(transcription2, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Theory]
    [InlineData("hˈɛlɪkˌɒptɐ", "h")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hɛlɪk")]
    [InlineData("hɛlɪkɒptɐ", "hˈɛlɪkˌɒptɐ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈɛlɪkˌɒ")]
    [InlineData("hˈɛlɪkˌɒptɐ", "hˈ")]
    public void StartsWithConsonantsAndVowelsCharSpan(string t1, string t2)
    {
        var transcription1 = SpeechSymbolSequence.Parse(t1, CultureInfo.InvariantCulture);
        var transcription2 = t2.AsSpan();
        Assert.True(transcription1.StartsWith(transcription2, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Fact]
    public void StartsWithConsonantsAndVowels_WithNonMatchingSequence_ShouldReturnFalse()
    {
        var transcription = SpeechSymbolSequence.Parse("hˈɛlɪkˌɒptɐ", CultureInfo.InvariantCulture);
        var prefix = SpeechSymbolSequence.Parse("z", CultureInfo.InvariantCulture);

        Assert.False(transcription.StartsWith(prefix, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Fact]
    public void StartsWithConsonantsAndVowelsCharSpan_WithNonMatchingSequence_ShouldReturnFalse()
    {
        var transcription = SpeechSymbolSequence.Parse("hˈɛlɪkˌɒptɐ", CultureInfo.InvariantCulture);

        Assert.False(transcription.StartsWith("z".AsSpan(), SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Theory]
    [MemberData(nameof(WordTranscriptions))]
    public void ParseInvariant(string transcription)
    {
        var sequence = SpeechSymbolSequence.ParseInvariant(transcription);
        Assert.False(sequence.IsEmpty);
    }

    [Theory]
    [MemberData(nameof(WordTranscriptions))]
    public void Equals_SameSymbols_True(string transcription)
    {
        var transcription1 = SpeechSymbolSequence.Parse(transcription, CultureInfo.InvariantCulture);
        var transcription2 = SpeechSymbolSequence.Parse(transcription, CultureInfo.InvariantCulture);
        Assert.True(transcription1.Equals(transcription2));
    }

    [Theory]
    [MemberData(nameof(WordTranscriptions))]
    public void Equals_SameChars_True(string transcription)
    {
        var sequence = SpeechSymbolSequence.Parse(transcription, CultureInfo.InvariantCulture);
        Assert.True(sequence.Equals(transcription.AsSpan()));
    }

    [Theory]
    [MemberData(nameof(WordTranscriptions))]
    public void TryFormat_Parse_Roundtrip(string transcription)
    {
        Span<char> buffer = stackalloc char[128];
        var sequence = SpeechSymbolSequence.Parse(transcription, CultureInfo.InvariantCulture);

        var formatted = sequence.TryFormat(buffer, out var charsWritten, default, null);
        Assert.True(formatted);

        var parsed = SpeechSymbolSequence.Parse(buffer[..charsWritten], CultureInfo.InvariantCulture);
        Assert.Equal(sequence, parsed);
    }

    [Fact]
    public void GetRepeatableHashCode_ReturnsExpectedValue()
    {
        var value = SpeechSymbolSequence.Parse("hɛlɪkɒptɐ", CultureInfo.InvariantCulture);
        Assert.Equal(3774544766252701229u, value.GetRepeatableHashCode());
    }

    [Fact]
    public void TryParse_WithPrecomposedNfcCharacter_NormalizesToDecomposedStrictIpa()
    {
        // U+0129 is 'i' with a tilde in one character, which strict IPA leaves out. Its canonical
        // decomposition is 'i' and the combining tilde U+0303, which strict IPA includes.
        var precomposed = "\u0129".AsSpan();
        var decomposed = SpeechSymbolSequence.Parse("i\u0303", CultureInfo.InvariantCulture);

        Assert.True(SpeechSymbolSequence.TryParse(precomposed, CultureInfo.InvariantCulture, out var fromPrecomposed));
        Assert.Equal(decomposed, fromPrecomposed);
    }

    [Fact]
    public void TryParse_WithALongRunOfCombiningMarks_ReturnsFalseBeforeItNormalizes()
    {
        // Two marks with different combining classes, in an order that normalization must change.
        const string pair = "\u0303\u0325";
        var longest = "\u0129" + string.Concat(Enumerable.Repeat(pair, 15));

        Assert.True(SpeechSymbolSequence.TryParse(longest, out var result));
        Assert.Equal(longest.Length + 1, result.Length);
        Assert.False(SpeechSymbolSequence.TryParse(longest + "\u0303", out _));
        Assert.True(SpeechSymbolSequence.TryParse(longest + "i" + pair, out _));

        // Normalization copies the text, so rejecting it without a copy shows that it was not normalized.
        var hostile = "\u0129" + string.Concat(Enumerable.Repeat(pair, 1000));
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        Assert.False(SpeechSymbolSequence.TryParse(hostile, out _));
        Assert.True(GC.GetAllocatedBytesForCurrentThread() - allocated < hostile.Length);

        // Text that is already strict IPA needs no normalization, so it has no limit.
        Assert.True(SpeechSymbolSequence.TryParse("i" + string.Concat(Enumerable.Repeat(pair, 100)), out _));
    }

    [Fact]
    public void TryParse_RejectsAnInvalidAsciiCharacterWithoutCopyingTheText()
    {
        var text = "ĩ" + new string('a', 100_000) + "g";
        _ = SpeechSymbolSequence.TryParse("g", out _);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Assert.False(SpeechSymbolSequence.TryParse(text, out var result));
        Assert.True(GC.GetAllocatedBytesForCurrentThread() - before < text.Length);
        Assert.True(result.IsEmpty);
    }

    [Fact]
    public void Parse_OfInvalidText_DoesNotRepeatItInTheMessage()
    {
        var exception = Assert.Throws<FormatException>(() => SpeechSymbolSequence.ParseInvariant("k1234"));

        Assert.DoesNotContain("1234", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TryParse_WithLoneSurrogate_ReturnsFalseInsteadOfThrowing()
    {
        // string.Normalize throws for text that is not valid UTF-16.
        Span<char> loneSurrogate = ['\uD800'];

        var result = SpeechSymbolSequence.TryParse(loneSurrogate, CultureInfo.InvariantCulture, out var sequence);

        Assert.False(result);
        Assert.Equal(default, sequence);
    }

    [Theory]
    [InlineData('\uFDD0')]
    [InlineData('\uFDEF')]
    [InlineData('\uFFFE')]
    [InlineData('\uFFFF')]
    public void TryParse_WithNoncharacter_ReturnsFalseInsteadOfThrowing(char value)
    {
        Assert.False(SpeechSymbolSequence.TryParse($"k{value}", CultureInfo.InvariantCulture, out _));
        Assert.False(SpeechSound.TryParse($"{value}", CultureInfo.InvariantCulture, out _));
        Assert.False(SpeechTranscription.TryParse($"[{value}]", CultureInfo.InvariantCulture, out _));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeechSound>($"\"\\u{(int)value:X4}\""));
    }

    [Theory]
    [InlineData("\u00E7\u0129", "\u00E7i\u0303")]
    [InlineData("c\u0327", "\u00E7")]
    [InlineData("c\u0327\u0325", "\u00E7\u0325")]
    [InlineData("\u00E7\u0334\u0129", "\u00E7\u0334i\u0303")]
    [InlineData("\u00E7\u0334\u0334\u0129", "\u00E7\u0334\u0334i\u0303")]
    [InlineData("c\u0334\u0334\u0334\u0327\u0325", "\u00E7\u0334\u0334\u0334\u0325")]
    [InlineData("\u00E7c\u0327c\u0129", "\u00E7\u00E7ci\u0303")]
    public void TryParse_WithADecomposition_KeepsCWithCedilla(string text, string expected)
    {
        Assert.True(SpeechSymbolSequence.TryParse(text, CultureInfo.InvariantCulture, out var result));
        Assert.Equal(expected, result.ToString());
    }

    [Theory]
    [InlineData("\u0327")]
    [InlineData("\u0334\u0327")]
    [InlineData("s\u0327")]
    [InlineData("c\u0327\u0327")]
    [InlineData("c\u0334\u0327\u0327\u0129")]
    public void TryParse_WithACedillaThatIsNotOnC_ReturnsFalse(string text)
    {
        Assert.False(SpeechSymbolSequence.TryParse(text, CultureInfo.InvariantCulture, out _));
    }

    [Theory]
    [InlineData("kæt", "g")]
    [InlineData("kæt", "GG99")]
    [InlineData("kæt", "gkæt")]
    [InlineData("kæt", "kægt")]
    [InlineData("kæt", "kæt9")]
    [InlineData("ɡəʊ", "gəʊ")]
    public void ConsonantsAndVowels_TextThatIsNotIpa_DoesNotMatch(string sequence, string text)
    {
        var value = SpeechSymbolSequence.ParseInvariant(sequence);

        Assert.False(value.Equals(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.False(value.Contains(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.False(value.StartsWith(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.Equal(-1, value.IndexOf(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Theory]
    [InlineData("kæt")]
    [InlineData("ˈk æ.tʼ")]
    [InlineData("k\u0301æt\u035C")]
    public void ConsonantsAndVowels_TextWithMarks_Matches(string text)
    {
        var value = SpeechSymbolSequence.ParseInvariant("ˌkæt");

        Assert.True(value.Equals(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.True(value.Contains(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.True(value.StartsWith(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.Equal(1, value.IndexOf(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Theory]
    [InlineData("pˈpːpɑ", "ppɑ", 2)]
    [InlineData("ˈpːpˌpɑ", "pɑ", 5)]
    [InlineData("ˈpːpˌpɑ", "ˌpːɑ", 5)]
    [InlineData("pɑpɑpɑt", "pɑpɑt", 2)]
    [InlineData("tpɑːpɑːs", "pɑs", 4)]
    [InlineData("ppp", "pppp", -1)]
    [InlineData("pppː", "ppɑ", -1)]
    [InlineData("pɑpɑ", "pɑs", -1)]
    [InlineData("", "p", -1)]
    public void IndexOf_ConsonantsAndVowels_AfterAPartialMatch_FindsTheFirstWholeMatch(
        string sequence,
        string text,
        int expected)
    {
        var value = SpeechSymbolSequence.ParseInvariant(sequence);

        Assert.Equal(expected, value.IndexOf(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.Equal(expected >= 0, value.Contains(text, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Theory]
    [InlineData(100)]
    [InlineData(5_000)]
    public void IndexOf_ConsonantsAndVowels_OfLongTextThatRepeats_CountsTheMarksBeforeTheMatch(int count)
    {
        var repeated = string.Concat(Enumerable.Repeat("pːɑ", count));
        var value = SpeechSymbolSequence.ParseInvariant("ˈ" + repeated + "t" + repeated);
        var half = string.Concat(Enumerable.Repeat("pɑ", count / 2));

        // The match ends at t, so it starts half of the repeats, of three symbols each, before t.
        var expected = 1 + (3 * (count - (count / 2)));

        Assert.Equal(expected, value.IndexOf(half + "t", SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.Equal(-1, value.IndexOf(half + "s", SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.Equal(-1, value.IndexOf(half + "s" + half, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.Equal(-1, value.IndexOf(value + "t", SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Fact]
    public void GetInitialSound_OfTheMaximumLength_CanBeFollowedByAnotherSound()
    {
        const string Longest = "aa\u02D0\u0303\u02E5\u02E6\u02E7\u02E8";

        Assert.Equal(SpeechSound.MaxLength, Longest.Length);
        Assert.Equal(Longest, SpeechSymbolSequence.ParseInvariant(Longest + "s").GetInitialSound().ToString());

        var tooLong = SpeechSymbolSequence.ParseInvariant(Longest + "\u02E9");
        _ = Assert.Throws<InvalidOperationException>(() => tooLong.GetInitialSound());
    }

    [Fact]
    public void EqualsObject_BoxedSpeechSymbolSequence_ReturnsTrueWhenEqual()
    {
        var seq1 = SpeechSymbolSequence.ParseInvariant("kæ");
        var seq2 = SpeechSymbolSequence.ParseInvariant("kæ");

        Assert.True(seq1.Equals((object)seq1));
        Assert.True(seq1.Equals((object)seq2));
        Assert.True(Equals(seq1, seq2));
        Assert.False(seq1.Equals((object)"kæ"));
    }

    [Fact]
    public void ConsonantsAndVowels_TrailingDiacriticsEmptyNeedleAndInitialSound_BehaveConsistently()
    {
        var seq = SpeechSymbolSequence.ParseInvariant("kæ");
        var trailingLong = SpeechSymbolSequence.ParseInvariant("kæː");
        var stressOnly = SpeechSymbolSequence.ParseInvariant("ˈ");

        Assert.True(seq.Contains("kæː".AsSpan(), SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.True(seq.Contains(trailingLong, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.True(seq.StartsWith("kæː".AsSpan(), SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.True(seq.StartsWith(ReadOnlySpan<char>.Empty, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
        Assert.Equal(0, seq.IndexOf(stressOnly, SpeechSymbolSequenceComparison.ConsonantsAndVowels));

        Assert.Equal(SpeechSound.Empty, stressOnly.GetInitialSound(includeInitialStressMarkers: false));
        Assert.Equal(SpeechSound.Empty, stressOnly.GetInitialSound(includeInitialStressMarkers: true));
    }

    [Fact]
    public void SpeechSymbol_ConsonantPlaceSets_IncludePalatalAndLabiodentalConsonantsWithoutDuplicates()
    {
        Assert.True(SpeechSymbol.IsConsonant('ç'));
        Assert.True(SpeechSymbol.IsConsonant('ʝ'));
        Assert.True(SpeechSymbol.IsConsonant('ʋ'));
        Assert.Contains('ç', SpeechSymbol.PalatalConsonants);
        Assert.Contains('ʝ', SpeechSymbol.PalatalConsonants);
        Assert.Contains('ʋ', SpeechSymbol.LabiodentalConsonants);
        Assert.DoesNotContain('ⱱ', SpeechSymbol.BilabialConsonants);
        Assert.DoesNotContain('ʃ', SpeechSymbol.AlveolarConsonants);
        Assert.DoesNotContain('ʒ', SpeechSymbol.AlveolarConsonants);
    }

    public static TheoryData<string> WordTranscriptions => TranscriptionData.Words;

    [Fact]
    public void ConsonantsAndVowels_AnAlternateSymbol_MatchesOnlyItself()
    {
        const SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.ConsonantsAndVowels;
        var word = SpeechSymbolSequence.ParseInvariant("ˈkæt");
        SpeechSymbolSequence alternate = [SpeechSymbol.VoicedVelarPlosiveAlt];
        SpeechSymbolSequence wordWithAlternate = [SpeechSymbol.PrimaryStress, .. alternate, .. word[1..]];
        var rest = word[2..];

        AssertSearch(word, alternate, -1, false);
        AssertSearch(wordWithAlternate, alternate, 1, true);
        AssertSearch(wordWithAlternate, rest, 3, false);

        static void AssertSearch(SpeechSymbolSequence sequence, SpeechSymbolSequence value, int index, bool starts)
        {
            Assert.Equal(index, sequence.IndexOf(value, comparison));
            Assert.Equal(index, sequence.IndexOf(value.AsCharSpan(), comparison));
            Assert.Equal(index >= 0, sequence.Contains(value, comparison));
            Assert.Equal(index >= 0, sequence.Contains(value.AsCharSpan(), comparison));
            Assert.Equal(starts, sequence.StartsWith(value, comparison));
            Assert.Equal(starts, sequence.StartsWith(value.AsCharSpan(), comparison));
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 1)]
    [InlineData(0, 2)]
    [InlineData(0, 6)]
    [InlineData(1, 0)]
    [InlineData(2, 0)]
    public void CopyConsonantsAndVowels_WithOverlappingBuffers_CopiesTheOriginalSymbols(int from, int to)
    {
        const string text = "ˈkæˌtɪ";
        var chars = new char[12];
        text.CopyTo(0, chars, from, text.Length);
        var symbols = new SpeechSymbol[12];
        SpeechSymbolSequence.ParseInvariant(text).AsSpan().CopyTo(symbols.AsSpan(from));

        SpeechSymbolSequence.CopyConsonantsAndVowels(chars.AsSpan(from, text.Length), chars.AsSpan(to), out var charCount);
        SpeechSymbolSequence.CopyConsonantsAndVowels(symbols.AsSpan(from, text.Length), symbols.AsSpan(to), out var symbolCount);

        Assert.Equal("kætɪ", new string(chars, to, charCount));
        Assert.Equal("kætɪ", new SpeechSymbolSequence(symbols.AsSpan(to, symbolCount)).ToString());
    }

    [Fact]
    public void CopyConsonantsAndVowels_IntoAShortBuffer_Throws()
    {
        var word = SpeechSymbolSequence.ParseInvariant("ˈkæt");

        _ = Assert.Throws<ArgumentException>(() =>
            SpeechSymbolSequence.CopyConsonantsAndVowels(word.AsSpan(), new SpeechSymbol[2], out _));
        _ = Assert.Throws<ArgumentException>(() =>
            SpeechSymbolSequence.CopyConsonantsAndVowels(word.AsCharSpan(), new char[2], out _));
    }

    [Fact]
    public void Addition_JoinsTheSymbols()
    {
        var joined = SpeechSymbolSequence.ParseInvariant("ˈkæ") + SpeechSymbolSequence.ParseInvariant("tɪ");

        Assert.Equal("ˈkætɪ", joined.ToString());
        Assert.Equal("t", (default(SpeechSymbolSequence) + SpeechSymbolSequence.ParseInvariant("t")).ToString());
    }

    [Fact]
    public void ConversionFromAString_ParsesIt()
    {
        Assert.Equal(SpeechSymbolSequence.ParseInvariant("ˈkæt"), (SpeechSymbolSequence)"ˈkæt");
        _ = Assert.Throws<FormatException>(() => (SpeechSymbolSequence)"cat!");
    }

    // Only CreateUnsafe shares memory with the caller.
    [Fact]
    public void Constructors_CopyTheSymbolsButCreateUnsafeDoesNot()
    {
        var symbols = SpeechSymbolSequence.ParseInvariant("kæt").AsMemory().ToArray();
        SpeechSymbolSequence[] copies =
        [
            new(symbols.AsEnumerable()),
            new(symbols.AsSpan()),
            new(symbols.AsMemory()),
            SpeechSymbolSequence.Create(symbols),
        ];
        var shared = SpeechSymbolSequence.CreateUnsafe(symbols);

        symbols[0] = SpeechSymbol.VoicedBilabialPlosive;

        Assert.All(copies, static copy => Assert.Equal("kæt", copy.ToString()));
        Assert.Equal("bæt", shared.ToString());
    }
}

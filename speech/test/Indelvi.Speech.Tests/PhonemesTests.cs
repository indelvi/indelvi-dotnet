// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using static Indelvi.Speech.Phonemes;

namespace Indelvi.Speech;

public sealed class PhonemesTests
{
    [Fact]
    public void KhNamesTheSamePhonemeAsTheCombiningSpelling()
    {
        Assert.Same(English.k͟h, English.Kh);
        Assert.Contains(English.Kh, English.Consonants);
    }

    [Fact]
    public void EnglishAllIsTheConsonantsAndVowels()
    {
        Assert.Equal(50, English.All.Count);
        Assert.True(English.All.SetEquals(English.Consonants.Union(English.Vowels)));
    }

    [Fact]
    public void EnglishAllAbstractionsAreUnique()
    {
        Assert.Equal(English.All.Count, English.All.DistinctBy(p => p.Abstraction).Count());
    }

    // Applications store values computed from this hash, so it must not change.
    [Fact]
    public void EnglishPhoneme_HasAPinnedRepeatableHash()
    {
        Assert.Equal(5562845251190013733ul, English.p.GetRepeatableHashCode());
    }

    [Fact]
    public void EnglishConsonantsCount()
    {
        Assert.Equal(26, English.Consonants.Count);
    }

    [Fact]
    public void EnglishConsonantsAreConsonants()
    {
        foreach (var p in English.Consonants)
        {
            Assert.True(p.IsConsonant, $"{p.Abstraction} not classified as consonant");
            Assert.False(p.IsVowel, $"{p.Abstraction} classified as vowel");
        }
    }

    [Fact]
    public void EnglishVowelsCount()
    {
        Assert.Equal(24, English.Vowels.Count);
    }

    [Fact]
    public void EnglishVowelsAreVowels()
    {
        foreach (var p in English.Vowels)
        {
            Assert.True(p.IsVowel, $"{p.Abstraction} not classified as vowel");
            Assert.False(p.IsConsonant, $"{p.Abstraction} classified as consonant");
        }
    }

    [Fact]
    public void EachRColoredVowelMatchesItsOwnPhoneme()
    {
        var nurse = SpeechSound.ParseInvariant("ɜ˞");
        var start = SpeechSound.ParseInvariant("ɑ˞");

        Assert.Equal([English.ur], English.All.Where(p => p.IsMatch(nurse)));
        Assert.Equal([English.ar], English.All.Where(p => p.IsMatch(start)));
    }

    [Theory]
    [InlineData("ˈælɪɡˌeɪtɐ")]
    [InlineData("ˈænɪməlz")]
    public void WordsStartingWithA(string word)
    {
        var transcription = SpeechSymbolSequence.ParseInvariant(word);
        Assert.True(transcription.StartsWith(English.a.Abstraction, SpeechSymbolSequenceComparison.ConsonantsAndVowels));
    }

    [Theory]
    [InlineData("bˈɑːθɹuːm")]
    [InlineData("blˈækbəɹi")]
    public void WordsStartingWithB(string word)
    {
        var transcription = SpeechSymbolSequence.ParseInvariant(word);
        Assert.True(transcription.StartsWith(English.b.Abstraction));
    }

    [Theory]
    [InlineData("kˈæbɪdʒ")]
    [InlineData("kˈeɪks")]
    public void WordsStartingWithK(string word)
    {
        var transcription = SpeechSymbolSequence.ParseInvariant(word);
        Assert.True(transcription.StartsWith(English.k.Abstraction));
    }

    [Theory]
    [MemberData(nameof(WordTranscriptions))]
    public void InitialSoundsArePhonemes(string word)
    {
        var sequence = SpeechSymbolSequence.ParseInvariant(word);
        var initialSound = sequence.GetInitialSound();
        Assert.Contains(English.All, p => p.Abstraction == initialSound || p.Allophones.Contains(initialSound));
    }

    [Theory]
    [InlineData("dʒˈʌmp")]
    [InlineData("d\u0361ʒʌmp")]
    public void InitialAffricateIsJ(string word)
    {
        var initialSound = SpeechSymbolSequence.ParseInvariant(word).GetInitialSound();

        Assert.Equal(English.j, Assert.Single(English.All, p => p.IsMatch(initialSound)));
    }

    [Theory]
    [InlineData("tʃˈiːz")]
    [InlineData("t\u0361ʃiːz")]
    public void InitialAffricateIsCh(string word)
    {
        var initialSound = SpeechSymbolSequence.ParseInvariant(word).GetInitialSound();

        Assert.Equal(English.ch, Assert.Single(English.All, p => p.IsMatch(initialSound)));
    }

    [Fact]
    public void AnInitialPlosiveMatchesItsPhonemeWithAndWithoutAspiration()
    {
        AssertInitialPhoneme(English.p, "ˈpʰɪn", "ˈpɪn");
        AssertInitialPhoneme(English.t, "ˈtʰɒp", "ˈtɒp");
        AssertInitialPhoneme(English.k, "ˈkʰɪtən", "ˈkɪtən");

        static void AssertInitialPhoneme(Phoneme expected, params string[] words)
        {
            foreach (var word in words)
            {
                var initialSound = SpeechSymbolSequence.ParseInvariant(word).GetInitialSound();

                Assert.Equal(expected, Assert.Single(English.All, p => p.IsMatch(initialSound)));
            }
        }
    }

    public static TheoryData<string> WordTranscriptions => TranscriptionData.Words;
}

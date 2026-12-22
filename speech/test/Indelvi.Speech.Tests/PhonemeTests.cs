// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Globalization;

namespace Indelvi.Speech;

public sealed class PhonemeTests
{
    [Fact]
    public void Init()
    {
        var p = new Phoneme()
        {
            Language = LanguageCode2.English,
            Abstraction = SpeechSound.VoicelessBilabialPlosive,
            Allophones = []
        };

        Assert.Equal(LanguageCode2.English, p.Language);
        Assert.Equal(SpeechSound.VoicelessBilabialPlosive, p.Abstraction);
    }

    [Fact]
    public void GetRepeatableHashCode()
    {
        var p = new Phoneme()
        {
            Language = LanguageCode2.English,
            Abstraction = SpeechSound.VoicelessBilabialPlosive,
            Allophones = []
        };

        Assert.Equal(8853934509096893443u, p.GetRepeatableHashCode());
    }

    [Fact]
    public void IsConsonant_DerivesFromAbstraction()
    {
        var p = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        Assert.True(p.IsConsonant);
        Assert.False(p.IsVowel);
    }

    [Fact]
    public void IsVowel_DerivesFromAbstraction()
    {
        var p = NewPhoneme(SpeechSound.OpenFrontUnroundedVowel);
        Assert.True(p.IsVowel);
        Assert.False(p.IsConsonant);
    }

    [Fact]
    public void Equals_SameValues_True()
    {
        var a = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        var b = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.True(a == b);
        Assert.False(a != b);
    }

    [Fact]
    public void Equals_DifferentAbstraction_False()
    {
        var a = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        var b = NewPhoneme(SpeechSound.OpenFrontUnroundedVowel);
        Assert.False(a.Equals(b));
        Assert.False(a == b);
        Assert.True(a != b);
    }

    [Fact]
    public void Equals_DifferentObject_False()
    {
        var a = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        Assert.False(a.Equals("not-a-phoneme"));
        Assert.False(a.Equals(null));
    }

    [Fact]
    public void Equals_Null_HandledByOperators()
    {
        Phoneme? a = null;
        Phoneme? b = null;
        Assert.True(Phoneme.Equals(a, b));
#pragma warning disable CA1508 // explicit null-vs-null check on the operator overloads
        Assert.True(a == b);
        Assert.False(a != b);
#pragma warning restore CA1508
    }

    [Fact]
    public void Equals_OneNull_False()
    {
        var a = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        Phoneme? b = null;
        Assert.False(Phoneme.Equals(a, b));
        Assert.False(Phoneme.Equals(b, a));
    }

    [Fact]
    public void GetHashCode_StableForEqualPhonemes()
    {
        var a = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        var b = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void IsMatch_WithAbstraction_True()
    {
        var p = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        Assert.True(p.IsMatch(SpeechSound.VoicelessBilabialPlosive));
    }

    [Fact]
    public void IsMatch_WithUnrelatedSound_False()
    {
        var p = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        Assert.False(p.IsMatch(SpeechSound.OpenFrontUnroundedVowel));
    }

    [Fact]
    public void ToString_NoAllophones_FormatsAbstractionAndLanguage()
    {
        var p = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        var s = p.ToString();
        Assert.Contains("/", s, StringComparison.Ordinal);
        Assert.Contains("(en)", s, StringComparison.Ordinal);
    }

    [Fact]
    public void ToString_WithAllophones_ListsThem()
    {
        Assert.Equal("/p/ (en) [ [pʰ] ]", Phonemes.English.p.ToString());
        Assert.Equal("/v/ (en) [ [β], [v̥] ]", Phonemes.English.v.ToString());
    }

    [Fact]
    public void ToTranscription_ReturnsPhonemicTranscription()
    {
        var p = NewPhoneme(SpeechSound.VoicelessBilabialPlosive);
        var t = p.ToTranscription();
        Assert.Equal(TranscriptionNotation.Phonemic, t.Notation);
    }

    [Fact]
    public void Deserialize_WithNullAllophones_HasNoAllophones()
    {
        var p = JsonSerializer.Deserialize<Phoneme>("{\"language\":\"en\",\"abstraction\":\"p\",\"allophones\":null}");

        Assert.NotNull(p);
        Assert.Empty(p.Allophones);
        Assert.Equal(NewPhoneme(SpeechSound.VoicelessBilabialPlosive), p);
        Assert.False(p.IsMatch(SpeechSound.VoicedBilabialPlosive));
        Assert.Equal("/p/ (en)", p.ToString());
    }

    private static Phoneme NewPhoneme(SpeechSound sound)
    {
        return new Phoneme
        {
            Language = LanguageCode2.English,
            Abstraction = sound,
            Allophones = [],
        };
    }
}

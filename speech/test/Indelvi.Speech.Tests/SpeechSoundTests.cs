// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Reflection;
using System.Text.Json;

namespace Indelvi.Speech;

public sealed class SpeechSoundTests
{
    [Theory]
    [MemberData(nameof(SpeechSounds))]
    public void Equality(SpeechSound p)
    {
        var p2 = SpeechSound.ParseInvariant(p.ToString());
        Assert.Equal(p, p2);
    }

    [Theory]
    [MemberData(nameof(SpeechSounds))]
    public void Serialize(SpeechSound p)
    {
        var json = JsonSerializer.Serialize(p);
        var expected = JsonSerializer.Serialize(p.ToString());

        Assert.Equal(expected, json);
    }

    [Theory]
    [MemberData(nameof(SpeechSounds))]
    public void SerializeWithRelaxedJsonEscaping(SpeechSound p)
    {
        var json = JsonSerializer.Serialize(p, TestJson.RelaxedEscaping);
        Assert.Equal($"\"{p}\"", json);
    }

    [Theory]
    [MemberData(nameof(SpeechSounds))]
    public void SerializeDeserialize(SpeechSound p)
    {
        var json = JsonSerializer.Serialize(p);
        var deserialized = JsonSerializer.Deserialize<SpeechSound>(json);
        Assert.Equal(p, deserialized);
    }

    [Theory]
    [MemberData(nameof(SpeechSounds))]
    public void SerializeDeserializeWithRelaxedJsonEscaping(SpeechSound p)
    {
        var json = JsonSerializer.Serialize(p, TestJson.RelaxedEscaping);
        var deserialized = JsonSerializer.Deserialize<SpeechSound>(json);
        Assert.Equal(p, deserialized);
    }

    [Fact]
    public void GetRepeatableHashCode_ReturnsExpectedValue()
    {
        var value = SpeechSound.ParseInvariant("b");
        Assert.Equal(11835835476309421758u, value.GetRepeatableHashCode());
    }

    [Fact]
    public void GetRepeatableHashCode_ReturnsExpectedValue_2()
    {
        var s = SpeechSound.ParseInvariant("dʒ");
        Assert.Equal(4428507752335513923u, s.GetRepeatableHashCode());
        Assert.Equal(SpeechSymbol.VoicedAlveolarPlosive, SpeechSound.VoicedPostalveolarAffricate[0]);
        Assert.Equal(SpeechSymbol.TieBar, SpeechSound.VoicedPostalveolarAffricate[1]);
        Assert.Equal(SpeechSymbol.VoicedPostalveolarFricative, SpeechSound.VoicedPostalveolarAffricate[2]);
    }

    public static TheoryData<SpeechSound> SpeechSounds
    {
        get
        {
            var data = new TheoryData<SpeechSound>()
            {
                SpeechSound.ParseInvariant("b"),
                SpeechSound.ParseInvariant("d"),
                SpeechSound.ParseInvariant("ð"),
                SpeechSound.ParseInvariant("dʒ"),
                SpeechSound.ParseInvariant("f"),
                SpeechSound.ParseInvariant("ɡ"), // U+0261
                SpeechSound.ParseInvariant("h"),
                SpeechSound.ParseInvariant("j"),
                SpeechSound.ParseInvariant("k"),
                SpeechSound.ParseInvariant("l"),
                SpeechSound.ParseInvariant("m"),
                SpeechSound.ParseInvariant("n"),
                SpeechSound.ParseInvariant("ŋ"),
                SpeechSound.ParseInvariant("p"),
                SpeechSound.ParseInvariant("ɹ"),
                SpeechSound.ParseInvariant("s"),
                SpeechSound.ParseInvariant("ʃ"),
                SpeechSound.ParseInvariant("t"),
                SpeechSound.ParseInvariant("tʃ"),
                SpeechSound.ParseInvariant("v"),
                SpeechSound.ParseInvariant("w"),
                SpeechSound.ParseInvariant("z"),
                SpeechSound.ParseInvariant("ʒ"),
                SpeechSound.ParseInvariant("θ"),
                SpeechSound.ParseInvariant("ɒ"),
                SpeechSound.ParseInvariant("ɑː"),
                SpeechSound.ParseInvariant("æ"),
                SpeechSound.ParseInvariant("aɪ"),
                SpeechSound.ParseInvariant("aʊ"),
                SpeechSound.ParseInvariant("ɔː"),
                SpeechSound.ParseInvariant("ɔɪ"),
                SpeechSound.ParseInvariant("ə"),
                SpeechSound.ParseInvariant("eə"),
                SpeechSound.ParseInvariant("eɪ"),
                SpeechSound.ParseInvariant("əʊ"),
                SpeechSound.ParseInvariant("e"),
                SpeechSound.ParseInvariant("ɜː"),
                SpeechSound.ParseInvariant("ɪ"),
                SpeechSound.ParseInvariant("iː"),
                SpeechSound.ParseInvariant("ɪə"),
                SpeechSound.ParseInvariant("ʊ"),
                SpeechSound.ParseInvariant("uː"),
                SpeechSound.ParseInvariant("ʊə"),
                SpeechSound.ParseInvariant("ʌ"),
            };
            return data;
        }
    }

    [Theory]
    [InlineData("ˈkæt", true)]
    [InlineData("ˌtʃɪn", true)]
    [InlineData("ˈæpəl", false)]
    public void AStressedInitialSoundIsAConsonantOrAVowel(string word, bool consonant)
    {
        var sound = SpeechSymbolSequence.ParseInvariant(word).GetInitialSound(includeInitialStressMarkers: true);

        Assert.Equal(consonant, SpeechSound.IsConsonant(sound));
        Assert.Equal(!consonant, SpeechSound.IsVowel(sound));
    }

    [Fact]
    public void AWordBreakIsNeitherAConsonantNorAVowel()
    {
        Assert.True(SpeechSound.TryParse(" ", CultureInfo.InvariantCulture, out var sound));
        Assert.Equal(SpeechSound.IsVowel(sound), SpeechSound.IsVowel(" "));
        Assert.Equal(SpeechSound.IsConsonant(sound), SpeechSound.IsConsonant(" "));
        Assert.False(SpeechSound.IsConsonant(" "));
        Assert.False(SpeechSound.IsVowel(" "));
        _ = Assert.Throws<ArgumentException>(() => SpeechSound.IsConsonant(""));
        _ = Assert.Throws<ArgumentException>(() => SpeechSound.IsVowel("\t"));
    }

    [Fact]
    public void AStressMarkIsNeitherAConsonantNorAVowel()
    {
        Assert.False(SpeechSound.IsConsonant("ˈ"));
        Assert.False(SpeechSound.IsVowel("ˈ"));
    }

    [Fact]
    public void EverySymbolIsClassifiedAsItsSoundIs()
    {
        foreach (var value in SpeechSymbol.StrictIpa)
        {
            var symbol = new SpeechSymbol((char)value);

            foreach (var suffix in new[] { "", "\u02D0" })
            {
                var sound = SpeechSound.ParseInvariant(symbol + suffix);

                // A stress mark alone has no first symbol to classify.
                Assert.Equal(SpeechSymbol.IsConsonant(symbol), SpeechSound.IsConsonant(sound));
                Assert.Equal(SpeechSymbol.IsVowel(symbol), SpeechSound.IsVowel(sound));
            }
        }
    }

    [Theory]
    [InlineData("ju")]
    [InlineData("ju\u02D0")]
    [InlineData("\u02C8ju\u02D0")]
    public void YooIsAVowel(string sound)
    {
        Assert.True(SpeechSound.IsVowel(sound));
        Assert.False(SpeechSound.IsConsonant(sound));
    }

    [Fact]
    public void EveryNamedSoundIsInOneOfTheSets()
    {
        var named = typeof(SpeechSound)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.Name != nameof(SpeechSound.Empty))
            .Select(field => (field.Name, Sound: (SpeechSound)field.GetValue(null)!));

        foreach (var (name, sound) in named)
        {
            Assert.True(SpeechSound.Consonants.Contains(sound) != SpeechSound.Vowels.Contains(sound), name);
        }

        Assert.All(SpeechSound.Consonants, sound => Assert.True(SpeechSound.IsConsonant(sound)));
        Assert.All(SpeechSound.Vowels, sound => Assert.True(SpeechSound.IsVowel(sound)));
        Assert.Contains(SpeechSound.VoicedVelarLateralApproximant, SpeechSound.Velars);
        Assert.Contains(SpeechSound.VoicedPostalveolarApproximant, SpeechSound.PostAlveolars);
    }

    [Theory]
    [MemberData(nameof(Consonants))]
    public void IsConsonantReturnsTrueForConsonants(string sound)
    {
        Assert.True(SpeechSound.IsConsonant(sound));
    }

    [Theory]
    [MemberData(nameof(Vowels))]
    public void IsConsonantReturnsFalseForVowels(string sound)
    {
        Assert.False(SpeechSound.IsConsonant(sound));
    }

    [Theory]
    [MemberData(nameof(Vowels))]
    public void IsVowelReturnsTrueForVowels(string sound)
    {
        Assert.True(SpeechSound.IsVowel(sound));
    }

    [Theory]
    [MemberData(nameof(Consonants))]
    public void IsVowelReturnsFalseForConsonants(string sound)
    {
        Assert.False(SpeechSound.IsVowel(sound));
    }

    public static TheoryData<string> Consonants => [.. s_consonants];

    public static TheoryData<string> Vowels => [.. s_vowels];

    private static readonly string[] s_vowels =
    [
        // Close (High) Vowels
        "i", // close front unrounded vowel
        "y", // close front rounded vowel
        "ɨ", // close central unrounded vowel
        "ʉ", // close central rounded vowel
        "ɯ", // close back unrounded vowel
        "u", // close back rounded vowel

        // Near-Close (Near-High) Vowels
        "ɪ", // near-close near-front unrounded vowel
        "ʏ", // near-close near-front rounded vowel
        "ʊ", // near-close near-back rounded vowel

        // Close-Mid (High-Mid) Vowels
        "e", // close-mid front unrounded vowel
        "ø", // close-mid front rounded vowel
        "ɘ", // close-mid central unrounded vowel
        "ɵ", // close-mid central rounded vowel
        "ɤ", // close-mid back unrounded vowel
        "o", // close-mid back rounded vowel

        // Mid Vowel
        "ə", // schwa, mid central vowel

        // Open-Mid (Low-Mid) Vowels
        "ɛ", // open-mid front unrounded vowel
        "œ", // open-mid front rounded vowel
        "ɜ", // open-mid central unrounded vowel
        "ɞ", // open-mid central rounded vowel
        "ʌ", // open-mid back unrounded vowel
        "ɔ", // open-mid back rounded vowel

        // Near-Open Vowels
        "æ", // near-open front unrounded vowel
        "ɐ", // near-open central vowel

        // Open (Low) Vowels
        "a", // open front unrounded vowel
        "ɶ", // open front rounded vowel
        "ä", // open central unrounded vowel
        "ɑ", // open back unrounded vowel
        "ɒ", // open back rounded vowel

        // Vowels - Diphthongs
        "aɪ",
        "aʊ",
        "ɔɪ",
        "eɪ",
        "əʊ",
        "ɪə",
        "eə",
        "ʊə",

        // Vowels - Monophthongs (not above)
        "iː",
        "ɜː",
        "uː",
        "ɔː",
        "ɑː",
        "ɑːr",
    ];

    private static readonly string[] s_consonants =
    [
        // Bilabials
        "p", // voiceless bilabial plosive
        "b", // voiced bilabial plosive
        "m", // bilabial nasal
        "ʙ", // bilabial trill
        "ɸ", // voiceless bilabial fricative
        "β", // voiced bilabial fricative

        // Labiodentals
        "f", // voiceless labiodental fricative
        "v", // voiced labiodental fricative
        "ʋ", // labiodental approximant
        "ⱱ", // labiodental flap

        // Dentals
        "θ", // voiceless dental fricative
        "ð", // voiced dental fricative

        // Alveolars
        "t", // voiceless alveolar plosive
        "d", // voiced alveolar plosive
        "n", // alveolar nasal
        "r", // alveolar trill
        "s", // voiceless alveolar fricative
        "z", // voiced alveolar fricative
        "ɹ", // alveolar approximant
        "ɾ", // alveolar flap
        "ɬ", // voiceless alveolar lateral fricative
        "ɮ", // voiced alveolar lateral fricative
        "l", // alveolar lateral approximant

        // Post-Alveolars
        "ʃ", // voiceless postalveolar fricative
        "ʒ", // voiced postalveolar fricative
        "ʈ", // voiceless retroflex plosive
        "ɖ", // voiced retroflex plosive
        "ɳ", // retroflex nasal
        "ɻ", // retroflex approximant
        "ɽ", // retroflex flap
        "ʂ", // voiceless retroflex fricative
        "ʐ", // voiced retroflex fricative
        "ɭ", // retroflex lateral approximant

        // Palatals
        "c", // voiceless palatal plosive
        "ɟ", // voiced palatal plosive
        "ɲ", // palatal nasal
        "ç", // voiceless palatal fricative
        "ʝ", // voiced palatal fricative
        "j", // palatal approximant
        "ʎ", // palatal lateral approximant

        // Velars
        "k", // voiceless velar plosive
        "ɡ", // voiced velar plosive
        "ŋ", // velar nasal
        "x", // voiceless velar fricative
        "ɣ", // voiced velar fricative
        "w", // labial-velar approximant
        "ɰ", // velar approximant

        // Uvulars
        "q", // voiceless uvular plosive
        "ɢ", // voiced uvular plosive
        "ɴ", // uvular nasal
        "χ", // voiceless uvular fricative
        "ʁ", // voiced uvular fricative
        "ʀ", // uvular trill

        // Pharyngeals
        "ħ", // voiceless pharyngeal fricative
        "ʕ", // voiced pharyngeal fricative

        // Glottals
        "ʔ", // glottal plosive
        "h", // voiceless glottal fricative
        "ɦ",  // voiced glottal fricative

        "tʃ",
        "dʒ",
    ];
}

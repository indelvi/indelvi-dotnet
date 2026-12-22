// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

// Adapted from https://github.com/unicode-cookbook/cookbook: the documentation and definitions of the
// 'strict' and 'valid' character sets, from Steven Moran & Michael Cysouw. 2018. The Unicode Cookbook for
// Linguists: Managing writing systems using orthography profiles (Translation and Multilingual Natural
// Language Processing 10). Berlin: Language Science Press. http://langsci-press.org/catalog/book/176
// Copyright (c) 2018 Steven Moran and Michael Cysouw. Licensed under the Creative Commons Attribution 4.0
// International License. See THIRD-PARTY-NOTICES.txt.

using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Axiotypic.Values;
using Axiotypic.Values.Primitives;
using Axiotypic.Values.Primitives.Hashing;

namespace Indelvi.Speech;

/// <summary>
/// A symbol used to represent the sounds of language.
/// </summary>
[ComparableValue]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct SpeechSymbol
    : IComparableValue<SpeechSymbol, char>,
      IUtf8SpanSerializable<SpeechSymbol>,
      IRepeatableHash64
{
    /// <summary>
    /// Gets the maximum number of <see cref="char"/> values required to serialize a
    /// <see cref="SpeechSymbol"/>.
    /// </summary>
    public static int MaxSerializedCharLength => 1;

    /// <summary>
    /// Gets the maximum number of <see cref="byte"/> values required to serialize a
    /// <see cref="SpeechSymbol"/> as UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 3;

    /// <summary>
    /// Initializes a new <see cref="SpeechSymbol"/> from the specified character.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="value"/> is not a valid IPA symbol.
    /// </exception>
    public SpeechSymbol(char value) : this(value, false)
    {
    }

    /// <summary>
    /// Gets the underlying character value of this <see cref="SpeechSymbol"/>.
    /// </summary>
    public char Value => _value;

    /// <summary>
    /// Attempts to create a <see cref="SpeechSymbol"/> from the specified character
    /// using <see cref="SpeechSymbolComparison.Exact"/> matching.
    /// </summary>
    public static bool TryCreate(char value, out SpeechSymbol symbol)
    {
        return TryCreate(value, SpeechSymbolComparison.Exact, out symbol);
    }

    /// <summary>
    /// Attempts to create a <see cref="SpeechSymbol"/> from the specified character
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool TryCreate(char value, SpeechSymbolComparison comparison, out SpeechSymbol symbol)
    {
        if (IsValidValue(value))
        {
            symbol = new(value, true);
            return true;
        }

        if (comparison == SpeechSymbolComparison.Exact)
        {
            symbol = default;
            return false;
        }

        if (s_equivalenceMappings.TryGetValue(value, out symbol))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Determines whether the specified character is a valid <see cref="SpeechSymbol"/> value
    /// (a strict-IPA character).
    /// </summary>
    public static bool IsValidValue(char value)
    {
        return IsStrictIpaSymbol(value);
    }

    /// <summary>
    /// Determines whether the character belongs to the configured <see cref="StrictIpa"/> set.
    /// </summary>
    /// <remarks>
    /// The set is based on the constrained encoding described in
    /// <see href="https://github.com/unicode-cookbook/cookbook">The Unicode Cookbook for Linguists</see>.
    /// This implementation includes 161 code points, including its alternate global-rise and
    /// global-fall arrows.
    /// </remarks>
    public static bool IsStrictIpaSymbol(char c)
    {
        return s_strictIpaSet.Contains(c);
    }

    /// <summary>
    /// Determines whether the character belongs to <see cref="StrictIpa"/> or the additional
    /// <see cref="ValidIpa"/> set of alternative IPA encodings.
    /// </summary>
    /// <remarks>
    /// Alternative encodings can represent the same sound with different code points. This
    /// method checks a single character; it does not normalize a transcription or order diacritics.
    /// </remarks>
    public static bool IsValidIpaSymbol(char c)
    {
        return IsStrictIpaSymbol(c) || s_validIpaSet.Contains(c);
    }

    /// <summary>
    /// Determines if all of characters in the specified sequence are 'strict' IPA characters.
    /// Returns <see langword="true"/> if the sequence is empty. Strict-IPA represents a strongly
    /// constrained subset of IPA geared toward uniqueness of encoding.
    /// </summary>
    /// <param name="chars">The sequence of characters to evaluate.</param>
    /// <returns><see langword="true"/> if all of characters in the specified sequence are 'strict'
    /// IPA characters or the sequence is empty; otherwise <see langword="false"/>.</returns>
    public static bool AllStrictIpa(ReadOnlySpan<char> chars)
    {
        foreach (var c in chars)
        {
            if (!IsStrictIpaSymbol(c))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether all of the characters in <paramref name="chars"/> are 'valid' IPA
    /// characters. Returns <see langword="true"/> if the sequence is empty.
    /// </summary>
    public static bool AllValidIpa(ReadOnlySpan<char> chars)
    {
        foreach (var c in chars)
        {
            if (!IsValidIpaSymbol(c))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether every <see cref="SpeechSymbol"/> in <paramref name="chars"/> is a
    /// consonant or a vowel. Returns <see langword="true"/> if the sequence is empty.
    /// </summary>
    public static bool AllConsonantOrVowel(ReadOnlySpan<SpeechSymbol> chars)
    {
        foreach (var c in chars)
        {
            if (!IsConsonantOrVowel(c))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether every character in <paramref name="chars"/> is a consonant or a
    /// vowel IPA symbol. Returns <see langword="true"/> if the sequence is empty.
    /// </summary>
    public static bool AllConsonantOrVowel(ReadOnlySpan<char> chars)
    {
        foreach (var c in chars)
        {
            if (!IsConsonantOrVowel(c))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether none of the <see cref="SpeechSymbol"/> values in <paramref name="chars"/>
    /// is a consonant or a vowel. Returns <see langword="true"/> if the sequence is empty.
    /// </summary>
    public static bool NoneConsonantOrVowel(ReadOnlySpan<SpeechSymbol> chars)
    {
        foreach (var c in chars)
        {
            if (IsConsonantOrVowel(c))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether none of the characters in <paramref name="chars"/> is a consonant
    /// or a vowel IPA symbol. Returns <see langword="true"/> if the sequence is empty.
    /// </summary>
    public static bool NoneConsonantOrVowel(ReadOnlySpan<char> chars)
    {
        foreach (var c in chars)
        {
            if (IsConsonantOrVowel(c))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether this <see cref="SpeechSymbol"/> is equal to <paramref name="c"/>
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public bool Equals(char c, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        if (_value == c)
        {
            return true;
        }

        if (comparison == SpeechSymbolComparison.Exact)
        {
            return false;
        }

        return s_equivalenceMappings.TryGetValue(c, out var symbol) && symbol._value == _value;
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents a consonant.
    /// </summary>
    public static bool IsConsonant(SpeechSymbol symbol)
    {
        return s_consonantsSet.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents a diacritic.
    /// </summary>
    public static bool IsDiacritic(SpeechSymbol symbol)
    {
        return s_diacriticsSet.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents a
    /// suprasegmental marker.
    /// </summary>
    public static bool IsSuprasegmental(SpeechSymbol symbol)
    {
        return s_suprasegmentalsSet.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents a vowel.
    /// </summary>
    public static bool IsVowel(SpeechSymbol symbol)
    {
        return s_vowelsSet.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents either a
    /// consonant or a vowel.
    /// </summary>
    public static bool IsConsonantOrVowel(SpeechSymbol symbol)
    {
        return s_consonantsAndVowelsSet.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified character represents a consonant IPA symbol,
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsConsonant(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_consonantsSet, symbol, comparison);
    }

    /// <summary>
    /// Determines whether the specified character represents a diacritic IPA symbol,
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsDiacritic(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_diacriticsSet, symbol, comparison);
    }

    /// <summary>
    /// Determines whether the specified character represents a suprasegmental IPA symbol,
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsSuprasegmental(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_suprasegmentalsSet, symbol, comparison);
    }

    /// <summary>
    /// Determines whether the specified character represents a vowel IPA symbol,
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsVowel(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_vowelsSet, symbol, comparison);
    }

    /// <summary>
    /// Determines whether the specified character represents either a consonant or a vowel
    /// IPA symbol, using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsConsonantOrVowel(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_consonantsAndVowelsSet, symbol, comparison);
    }

    private static bool Contains(FrozenSet<uint> symbols, char c, SpeechSymbolComparison comparison)
    {
        if (symbols.Contains(c))
        {
            return true;
        }

        if (comparison == SpeechSymbolComparison.Exact)
        {
            return false;
        }

        return s_equivalenceMappings.TryGetValue(c, out var symbol) && symbols.Contains(symbol._value);
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }

#pragma warning disable CA2225 // Operator overloads have named alternates
    /// <summary>
    /// Converts a <see cref="SpeechSymbol"/> to its underlying Unicode code point as an
    /// <see cref="int"/>.
    /// </summary>
    public static implicit operator int(SpeechSymbol value)
#pragma warning restore CA2225 // Operator overloads have named alternates
    {
        return value._value;
    }

#pragma warning disable CA2225 // Operator overloads have named alternates
    /// <summary>
    /// Converts a <see cref="SpeechSymbol"/> to its underlying Unicode code point as a
    /// <see cref="uint"/>.
    /// </summary>
    public static implicit operator uint(SpeechSymbol value)
#pragma warning restore CA2225 // Operator overloads have named alternates
    {
        return value._value;
    }

    // --------------------------------------------------------------------------------------------
    // 'Strict-IPA' (see https://github.com/unicode-cookbook/cookbook, Chapter 5)

    /// <summary>
    /// The Unicode 'latin small letter a' <c>a</c> character, used to represent open front unrounded.
    /// </summary>
    public static readonly SpeechSymbol OpenFrontUnrounded = new((char)0x0061, true);

    /// <summary>
    /// The Unicode 'latin small letter ae' <c>æ</c> character, used to represent raised open front unrounded.
    /// </summary>
    public static readonly SpeechSymbol RaisedOpenFrontUnrounded = new((char)0x00E6, true);

    /// <summary>
    /// The Unicode 'latin small letter turned a' <c>ɐ</c> character, used to represent lowered schwa.
    /// </summary>
    public static readonly SpeechSymbol LoweredSchwa = new((char)0x0250, true);

    /// <summary>
    /// The Unicode 'latin small letter alpha' <c>ɑ</c> character, used to represent open back unrounded.
    /// </summary>
    public static readonly SpeechSymbol OpenBackUnrounded = new((char)0x0251, true);

    /// <summary>
    /// The Unicode 'latin small letter turned alpha' <c>ɒ</c> character, used to represent open back rounded.
    /// </summary>
    public static readonly SpeechSymbol OpenBackRounded = new((char)0x0252, true);

    /// <summary>
    /// The Unicode 'latin small letter b' <c>b</c> character, used to represent voiced bilabial plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedBilabialPlosive = new((char)0x0062, true);

    /// <summary>
    /// The Unicode 'latin letter small capital b' <c>ʙ</c> character, used to represent voiced bilabial trill.
    /// </summary>
    public static readonly SpeechSymbol VoicedBilabialTrill = new((char)0x0299, true);

    /// <summary>
    /// The Unicode 'latin small letter b with hook' <c>ɓ</c> character, used to represent voiced bilabial implosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedBilabialImplosive = new((char)0x0253, true);

    /// <summary>
    /// The Unicode 'latin small letter c' <c>c</c> character, used to represent voiceless palatal plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicelessPalatalPlosive = new((char)0x0063, true);

    /// <summary>
    /// The Unicode 'latin small letter c with cedilla' <c>ç</c> character, used to represent voiceless palatal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessPalatalFricative = new((char)0x00E7, true);

    /// <summary>
    /// The Unicode 'latin small letter c with curl' <c>ɕ</c> character, used to represent voiceless alveolo-palatal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessAlveoloPalatalFricative = new((char)0x0255, true);

    /// <summary>
    /// The Unicode 'latin small letter d' <c>d</c> character, used to represent voiced alveolar plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveolarPlosive = new((char)0x0064, true);

    /// <summary>
    /// The Unicode 'latin small letter eth' <c>ð</c> character, used to represent voiced dental fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedDentalFricative = new((char)0x00F0, true);

    /// <summary>
    /// The Unicode 'latin small letter d with tail' <c>ɖ</c> character, used to represent voiced retroflex plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedRetroflexPlosive = new((char)0x0256, true);

    /// <summary>
    /// The Unicode 'latin small letter d with hook' <c>ɗ</c> character, used to represent voiced dental/alveolar implosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedDentalAlveolarImplosive = new((char)0x0257, true);

    /// <summary>
    /// The Unicode 'latin small letter e' <c>e</c> character, used to represent close-mid front unrounded.
    /// </summary>
    public static readonly SpeechSymbol CloseMidFrontUnrounded = new((char)0x0065, true);

    /// <summary>
    /// The Unicode 'latin small letter schwa' <c>ə</c> character, used to represent mid-central schwa.
    /// </summary>
    public static readonly SpeechSymbol MidCentralSchwa = new((char)0x0259, true);

    /// <summary>
    /// The Unicode 'latin small letter open e' <c>ɛ</c> character, used to represent open-mid front unrounded.
    /// </summary>
    public static readonly SpeechSymbol OpenMidFrontUnrounded = new((char)0x025B, true);

    /// <summary>
    /// The Unicode 'latin small letter reversed e' <c>ɘ</c> character, used to represent close-mid central unrounded.
    /// </summary>
    public static readonly SpeechSymbol CloseMidCentralUnrounded = new((char)0x0258, true);

    /// <summary>
    /// The Unicode 'latin small letter reversed open e' <c>ɜ</c> character, used to represent open-mid central unrounded.
    /// </summary>
    public static readonly SpeechSymbol OpenMidCentralUnrounded = new((char)0x025C, true);

    /// <summary>
    /// The Unicode 'latin small letter closed reversed open e' <c>ɞ</c> character, used to represent open-mid central rounded.
    /// </summary>
    public static readonly SpeechSymbol OpenMidCentralRounded = new((char)0x025E, true);

    /// <summary>
    /// The Unicode 'latin small letter f' <c>f</c> character, used to represent voiceless labiodental fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessLabiodentalFricative = new((char)0x0066, true);

    /// <summary>
    /// The Unicode 'latin small letter script g' <c>ɡ</c> character, used to represent voiced velar plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedVelarPlosive = new((char)0x0261, true);

    /// <summary>
    /// The Unicode 'latin letter small capital g' <c>ɢ</c> character, used to represent voiced uvular plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedUvularPlosive = new((char)0x0262, true);

    /// <summary>
    /// The Unicode 'latin small letter g with hook' <c>ɠ</c> character, used to represent voiced velar implosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedVelarImplosive = new((char)0x0260, true);

    /// <summary>
    /// The Unicode 'latin letter small capital g with hook' <c>ʛ</c> character, used to represent voiced uvular implosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedUvularImplosive = new((char)0x029B, true);

    /// <summary>
    /// The Unicode 'latin small letter rams horn' <c>ɤ</c> character, used to represent close-mid back unrounded.
    /// </summary>
    public static readonly SpeechSymbol CloseMidBackUnrounded = new((char)0x0264, true);

    /// <summary>
    /// The Unicode 'latin small letter gamma' <c>ɣ</c> character, used to represent voiced velar fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedVelarFricative = new((char)0x0263, true);

    /// <summary>
    /// The Unicode 'latin small letter h' <c>h</c> character, used to represent voiceless glottal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessGlottalFricative = new((char)0x0068, true);

    /// <summary>
    /// The Unicode 'latin small letter h with stroke' <c>ħ</c> character, used to represent voiceless pharyngeal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessPharyngealFricative = new((char)0x0127, true);

    /// <summary>
    /// The Unicode 'latin letter small capital h' <c>ʜ</c> character, used to represent voiceless epiglottal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessEpiglottalFricative = new((char)0x029C, true);

    /// <summary>
    /// The Unicode 'latin small letter h with hook' <c>ɦ</c> character, used to represent voiced glottal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedGlottalFricative = new((char)0x0266, true);

    /// <summary>
    /// The Unicode 'latin small letter heng with hook' <c>ɧ</c> character, used to represent simultaneous voiceless postalveolar+velar fricative.
    /// </summary>
    public static readonly SpeechSymbol SimultaneousVoicelessPostalveolarVelarFricative = new((char)0x0267, true);

    /// <summary>
    /// The Unicode 'latin small letter turned h' <c>ɥ</c> character, used to represent voiced labial-palatal approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedLabialPalatalApproximant = new((char)0x0265, true);

    /// <summary>
    /// The Unicode 'latin small letter i' <c>i</c> character, used to represent close front unrounded.
    /// </summary>
    public static readonly SpeechSymbol CloseFrontUnrounded = new((char)0x0069, true);

    /// <summary>
    /// The Unicode 'latin letter small capital i' <c>ɪ</c> character, used to represent lax close front unrounded.
    /// </summary>
    public static readonly SpeechSymbol LaxCloseFrontUnrounded = new((char)0x026A, true);

    /// <summary>
    /// The Unicode 'latin small letter i with stroke' <c>ɨ</c> character, used to represent close central unrounded.
    /// </summary>
    public static readonly SpeechSymbol CloseCentralUnrounded = new((char)0x0268, true);

    /// <summary>
    /// The Unicode 'latin small letter j' <c>j</c> character, used to represent voiced palatal approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedPalatalApproximant = new((char)0x006A, true);

    /// <summary>
    /// The Unicode 'latin small letter j with crossed tail' <c>ʝ</c> character, used to represent voiced palatal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedPalatalFricative = new((char)0x029D, true);

    /// <summary>
    /// The Unicode 'latin small letter dotless j with stroke' <c>ɟ</c> character, used to represent voiced palatal plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedPalatalPlosive = new((char)0x025F, true);

    /// <summary>
    /// The Unicode 'latin small letter dotless j with stroke and hook' <c>ʄ</c> character, used to represent voiced palatal implosive.
    /// </summary>
    public static readonly SpeechSymbol VoicedPalatalImplosive = new((char)0x0284, true);

    /// <summary>
    /// The Unicode 'latin small letter k' <c>k</c> character, used to represent voiceless velar plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicelessVelarPlosive = new((char)0x006B, true);

    /// <summary>
    /// The Unicode 'latin small letter l' <c>l</c> character, used to represent voiced alveolar lateral approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveolarLateralApproximant = new((char)0x006C, true);

    /// <summary>
    /// The Unicode 'latin letter small capital l' <c>ʟ</c> character, used to represent voiced velar lateral approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedVelarLateralApproximant = new((char)0x029F, true);

    /// <summary>
    /// The Unicode 'latin small letter l with belt' <c>ɬ</c> character, used to represent voiceless alveolar lateral fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessAlveolarLateralFricative = new((char)0x026C, true);

    /// <summary>
    /// The Unicode 'latin small letter l with retroflex hook' <c>ɭ</c> character, used to represent voiced retroflex lateral approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedRetroflexLateralApproximant = new((char)0x026D, true);

    /// <summary>
    /// The Unicode 'latin small letter lezh' <c>ɮ</c> character, used to represent voiced alveolar lateral fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveolarLateralFricative = new((char)0x026E, true);

    /// <summary>
    /// The Unicode 'latin small letter turned y' <c>ʎ</c> character, used to represent voiced palatal lateral approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedPalatalLateralApproximant = new((char)0x028E, true);

    /// <summary>
    /// The Unicode 'latin small letter m' <c>m</c> character, used to represent voiced bilabial nasal.
    /// </summary>
    public static readonly SpeechSymbol VoicedBilabialNasal = new((char)0x006D, true);

    /// <summary>
    /// The Unicode 'latin small letter m with hook' <c>ɱ</c> character, used to represent voiced labiodental nasal.
    /// </summary>
    public static readonly SpeechSymbol VoicedLabiodentalNasal = new((char)0x0271, true);

    /// <summary>
    /// The Unicode 'latin small letter n' <c>n</c> character, used to represent voiced alveolar nasal.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveolarNasal = new((char)0x006E, true);

    /// <summary>
    /// The Unicode 'latin letter small capital n' <c>ɴ</c> character, used to represent voiced uvular nasal.
    /// </summary>
    public static readonly SpeechSymbol VoicedUvularNasal = new((char)0x0274, true);

    /// <summary>
    /// The Unicode 'latin small letter n with left hook' <c>ɲ</c> character, used to represent voiced palatal nasal.
    /// </summary>
    public static readonly SpeechSymbol VoicedPalatalNasal = new((char)0x0272, true);

    /// <summary>
    /// The Unicode 'latin small letter n with retroflex hook' <c>ɳ</c> character, used to represent voiced retroflex nasal.
    /// </summary>
    public static readonly SpeechSymbol VoicedRetroflexNasal = new((char)0x0273, true);

    /// <summary>
    /// The Unicode 'latin small letter eng' <c>ŋ</c> character, used to represent voiced velar nasal.
    /// </summary>
    public static readonly SpeechSymbol VoicedVelarNasal = new((char)0x014B, true);

    /// <summary>
    /// The Unicode 'latin small letter o' <c>o</c> character, used to represent close-mid back rounded.
    /// </summary>
    public static readonly SpeechSymbol CloseMidBackRounded = new((char)0x006F, true);

    /// <summary>
    /// The Unicode 'latin small letter o with stroke' <c>ø</c> character, used to represent close-mid front rounded.
    /// </summary>
    public static readonly SpeechSymbol CloseMidFrontRounded = new((char)0x00F8, true);

    /// <summary>
    /// The Unicode 'latin small ligature oe' <c>œ</c> character, used to represent open-mid front rounded.
    /// </summary>
    public static readonly SpeechSymbol OpenMidFrontRounded = new((char)0x0153, true);

    /// <summary>
    /// The Unicode 'latin letter small capital oe' <c>ɶ</c> character, used to represent open front rounded.
    /// </summary>
    public static readonly SpeechSymbol OpenFrontRounded = new((char)0x0276, true);

    /// <summary>
    /// The Unicode 'latin small letter open o' <c>ɔ</c> character, used to represent open-mid back rounded.
    /// </summary>
    public static readonly SpeechSymbol OpenMidBackRounded = new((char)0x0254, true);

    /// <summary>
    /// The Unicode 'latin small letter barred o' <c>ɵ</c> character, used to represent close-mid central rounded.
    /// </summary>
    public static readonly SpeechSymbol CloseMidCentralRounded = new((char)0x0275, true);

    /// <summary>
    /// The Unicode 'latin small letter p' <c>p</c> character, used to represent voiceless bilabial plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicelessBilabialPlosive = new((char)0x0070, true);

    /// <summary>
    /// The Unicode 'latin small letter phi' <c>ɸ</c> character, used to represent voiceless bilabial fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessBilabialFricative = new((char)0x0278, true);

    /// <summary>
    /// The Unicode 'latin small letter q' <c>q</c> character, used to represent voiceless uvular plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicelessUvularPlosive = new((char)0x0071, true);

    /// <summary>
    /// The Unicode 'latin small letter r' <c>r</c> character, used to represent voiced alveolar trill.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveolarTrill = new((char)0x0072, true);

    /// <summary>
    /// The Unicode 'latin letter small capital r' <c>ʀ</c> character, used to represent voiced uvular trill.
    /// </summary>
    public static readonly SpeechSymbol VoicedUvularTrill = new((char)0x0280, true);

    /// <summary>
    /// The Unicode 'latin small letter turned r' <c>ɹ</c> character, used to represent voiced alveolar approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveolarApproximant = new((char)0x0279, true);

    /// <summary>
    /// The Unicode 'latin small letter turned r with long leg' <c>ɺ</c> character, used to represent voiced alveolar lateral flap.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveolarLateralFlap = new((char)0x027A, true);

    /// <summary>
    /// The Unicode 'latin small letter turned r with hook' <c>ɻ</c> character, used to represent voiced retroflex approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedRetroflexApproximant = new((char)0x027B, true);

    /// <summary>
    /// The Unicode 'latin small letter r with tail' <c>ɽ</c> character, used to represent voiced retroflex tap.
    /// </summary>
    public static readonly SpeechSymbol VoicedRetroflexTap = new((char)0x027D, true);

    /// <summary>
    /// The Unicode 'latin small letter r with fishhook' <c>ɾ</c> character, used to represent voiced alveolar tap.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveolarTap = new((char)0x027E, true);

    /// <summary>
    /// The Unicode 'latin letter small capital inverted r' <c>ʁ</c> character, used to represent voiced uvular fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedUvularFricative = new((char)0x0281, true);

    /// <summary>
    /// The Unicode 'latin small letter s' <c>s</c> character, used to represent voiceless alveolar fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessAlveolarFricative = new((char)0x0073, true);

    /// <summary>
    /// The Unicode 'latin small letter s with hook' <c>ʂ</c> character, used to represent voiceless retroflex fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessRetroflexFricative = new((char)0x0282, true);

    /// <summary>
    /// The Unicode 'latin small letter esh' <c>ʃ</c> character, used to represent voiceless postalveolar fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessPostalveolarFricative = new((char)0x0283, true);

    /// <summary>
    /// The Unicode 'latin small letter t' <c>t</c> character, used to represent voiceless alveolar plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicelessAlveolarPlosive = new((char)0x0074, true);

    /// <summary>
    /// The Unicode 'latin small letter t with retroflex hook' <c>ʈ</c> character, used to represent voiceless retroflex plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicelessRetroflexPlosive = new((char)0x0288, true);

    /// <summary>
    /// The Unicode 'latin small letter u' <c>u</c> character, used to represent close back rounded.
    /// </summary>
    public static readonly SpeechSymbol CloseBackRounded = new((char)0x0075, true);

    /// <summary>
    /// The Unicode 'latin small letter u bar' <c>ʉ</c> character, used to represent close central rounded.
    /// </summary>
    public static readonly SpeechSymbol CloseCentralRounded = new((char)0x0289, true);

    /// <summary>
    /// The Unicode 'latin small letter turned m' <c>ɯ</c> character, used to represent close back unrounded.
    /// </summary>
    public static readonly SpeechSymbol CloseBackUnrounded = new((char)0x026F, true);

    /// <summary>
    /// The Unicode 'latin small letter turned m with long leg' <c>ɰ</c> character, used to represent voiced velar approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedVelarApproximant = new((char)0x0270, true);

    /// <summary>
    /// The Unicode 'latin small letter upsilon' <c>ʊ</c> character, used to represent lax close back rounded.
    /// </summary>
    public static readonly SpeechSymbol LaxCloseBackRounded = new((char)0x028A, true);

    /// <summary>
    /// The Unicode 'latin small letter v' <c>v</c> character, used to represent voiced labiodental fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedLabiodentalFricative = new((char)0x0076, true);

    /// <summary>
    /// The Unicode 'latin small letter v with hook' <c>ʋ</c> character, used to represent voiced labiodental approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedLabiodentalApproximant = new((char)0x028B, true);

    /// <summary>
    /// The Unicode 'latin small letter v with right hook' <c>ⱱ</c> character, used to represent voiced labiodental flap.
    /// </summary>
    public static readonly SpeechSymbol VoicedLabiodentalFlap = new((char)0x2C71, true);

    /// <summary>
    /// The Unicode 'latin small letter turned v' <c>ʌ</c> character, used to represent open-mid back unrounded.
    /// </summary>
    public static readonly SpeechSymbol OpenMidBackUnrounded = new((char)0x028C, true);

    /// <summary>
    /// The Unicode 'latin small letter w' <c>w</c> character, used to represent voiced labial-velar approximant.
    /// </summary>
    public static readonly SpeechSymbol VoicedLabialVelarApproximant = new((char)0x0077, true);

    /// <summary>
    /// The Unicode 'latin small letter turned w' <c>ʍ</c> character, used to represent voiceless labial-velar fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessLabialVelarFricative = new((char)0x028D, true);

    /// <summary>
    /// The Unicode 'latin small letter x' <c>x</c> character, used to represent voiceless velar fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessVelarFricative = new((char)0x0078, true);

    /// <summary>
    /// The Unicode 'latin small letter y' <c>y</c> character, used to represent close front rounded.
    /// </summary>
    public static readonly SpeechSymbol CloseFrontRounded = new((char)0x0079, true);

    /// <summary>
    /// The Unicode 'latin letter small capital y' <c>ʏ</c> character, used to represent lax close front rounded.
    /// </summary>
    public static readonly SpeechSymbol LaxCloseFrontRounded = new((char)0x028F, true);

    /// <summary>
    /// The Unicode 'latin small letter z' <c>z</c> character, used to represent voiced alveolar fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveolarFricative = new((char)0x007A, true);

    /// <summary>
    /// The Unicode 'latin small letter z with retroflex hook' <c>ʐ</c> character, used to represent voiced retroflex fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedRetroflexFricative = new((char)0x0290, true);

    /// <summary>
    /// The Unicode 'latin small letter z with curl' <c>ʑ</c> character, used to represent voiced alveolo-palatal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedAlveoloPalatalFricative = new((char)0x0291, true);

    /// <summary>
    /// The Unicode 'latin small letter ezh' <c>ʒ</c> character, used to represent voiced postalveolar fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedPostalveolarFricative = new((char)0x0292, true);

    /// <summary>
    /// The Unicode 'latin letter glottal stop' <c>ʔ</c> character, used to represent voiceless glottal plosive.
    /// </summary>
    public static readonly SpeechSymbol VoicelessGlottalPlosive = new((char)0x0294, true);

    /// <summary>
    /// The Unicode 'latin letter pharyngeal voiced fricative' <c>ʕ</c> character, used to represent voiced pharyngeal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedPharyngealFricative = new((char)0x0295, true);

    /// <summary>
    /// The Unicode 'latin letter glottal stop with stroke' <c>ʡ</c> character, used to represent epiglottal plosive.
    /// </summary>
    public static readonly SpeechSymbol EpiglottalPlosive = new((char)0x02A1, true);

    /// <summary>
    /// The Unicode 'latin letter reversed glottal stop with stroke' <c>ʢ</c> character, used to represent voiced epiglottal fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedEpiglottalFricative = new((char)0x02A2, true);

    /// <summary>
    /// The Unicode 'latin letter dental click' <c>ǀ</c> character, used to represent voiceless dental click.
    /// </summary>
    public static readonly SpeechSymbol VoicelessDentalClick = new((char)0x01C0, true);

    /// <summary>
    /// The Unicode 'latin letter lateral click' <c>ǁ</c> character, used to represent voiceless alveolar lateral click.
    /// </summary>
    public static readonly SpeechSymbol VoicelessAlveolarLateralClick = new((char)0x01C1, true);

    /// <summary>
    /// The Unicode 'latin letter alveolar click' <c>ǂ</c> character, used to represent voiceless palatoalveolar click.
    /// </summary>
    public static readonly SpeechSymbol VoicelessPalatoalveolarClick = new((char)0x01C2, true);

    /// <summary>
    /// The Unicode 'latin letter retroflex click' <c>ǃ</c> character, used to represent voiceless (post)alveolar click.
    /// </summary>
    public static readonly SpeechSymbol VoicelessPostalveolarClick = new((char)0x01C3, true);

    /// <summary>
    /// The Unicode 'latin letter bilabial click' <c>ʘ</c> character, used to represent voiceless bilabial click.
    /// </summary>
    public static readonly SpeechSymbol VoicelessBilabialClick = new((char)0x0298, true);

    /// <summary>
    /// The Unicode 'greek small letter beta' <c>β</c> character, used to represent voiced bilabial fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicedBilabialFricative = new((char)0x03B2, true);

    /// <summary>
    /// The Unicode 'greek small letter theta' <c>θ</c> character, used to represent voiceless dental fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessDentalFricative = new((char)0x03B8, true);

    /// <summary>
    /// The Unicode 'greek small letter chi' <c>χ</c> character, used to represent voiceless uvular fricative.
    /// </summary>
    public static readonly SpeechSymbol VoicelessUvularFricative = new((char)0x03C7, true);

    /// <summary>
    /// The Unicode 'combining tilde overlay' <c>◌̴</c> character, used to represent velarized or pharyngealized.
    /// </summary>
    public static readonly SpeechSymbol VelarizedOrPharyngealized = new((char)0x0334, true);

    /// <summary>
    /// The Unicode 'combining seagull below' <c>◌̼</c> character, used to represent linguolabial.
    /// </summary>
    public static readonly SpeechSymbol Linguolabial = new((char)0x033C, true);

    /// <summary>
    /// The Unicode 'combining bridge below' <c>◌̪</c> character, used to represent dental.
    /// </summary>
    public static readonly SpeechSymbol Dental = new((char)0x032A, true);

    /// <summary>
    /// The Unicode 'combining square below' <c>◌̻</c> character, used to represent laminal.
    /// </summary>
    public static readonly SpeechSymbol Laminal = new((char)0x033B, true);

    /// <summary>
    /// The Unicode 'combining inverted bridge below' <c>◌̺</c> character, used to represent apical.
    /// </summary>
    public static readonly SpeechSymbol Apical = new((char)0x033A, true);

    /// <summary>
    /// The Unicode 'combining plus sign below' <c>◌̟</c> character, used to represent advanced.
    /// </summary>
    public static readonly SpeechSymbol Advanced = new((char)0x031F, true);

    /// <summary>
    /// The Unicode 'combining minus sign below' <c>◌̠</c> character, used to represent retracted.
    /// </summary>
    public static readonly SpeechSymbol Retracted = new((char)0x0320, true);

    /// <summary>
    /// The Unicode 'combining up tack below' <c>◌̝</c> character, used to represent raised.
    /// </summary>
    public static readonly SpeechSymbol Raised = new((char)0x031D, true);

    /// <summary>
    /// The Unicode 'combining down tack below' <c>◌̞</c> character, used to represent lowered.
    /// </summary>
    public static readonly SpeechSymbol Lowered = new((char)0x031E, true);

    /// <summary>
    /// The Unicode 'combining left tack below' <c>◌̘</c> character, used to represent advanced tongue root.
    /// </summary>
    public static readonly SpeechSymbol AdvancedTongueRoot = new((char)0x0318, true);

    /// <summary>
    /// The Unicode 'combining right tack below' <c>◌̙</c> character, used to represent retracted tongue root.
    /// </summary>
    public static readonly SpeechSymbol RetractedTongueRoot = new((char)0x0319, true);

    /// <summary>
    /// The Unicode 'combining left half ring below' <c>◌̜</c> character, used to represent less rounded.
    /// </summary>
    public static readonly SpeechSymbol LessRounded = new((char)0x031C, true);

    /// <summary>
    /// The Unicode 'combining right half ring below' <c>◌̹</c> character, used to represent more rounded.
    /// </summary>
    public static readonly SpeechSymbol MoreRounded = new((char)0x0339, true);

    /// <summary>
    /// The Unicode 'combining caron below' <c>◌̬</c> character, used to represent voiced.
    /// </summary>
    public static readonly SpeechSymbol Voiced = new((char)0x032C, true);

    /// <summary>
    /// The Unicode 'combining ring below' <c>◌̥</c> character, used to represent voiceless.
    /// </summary>
    public static readonly SpeechSymbol Voiceless = new((char)0x0325, true);

    /// <summary>
    /// The Unicode 'combining tilde below' <c>◌̰</c> character, used to represent creaky voiced.
    /// </summary>
    public static readonly SpeechSymbol CreakyVoiced = new((char)0x0330, true);

    /// <summary>
    /// The Unicode 'combining diaeresis below' <c>◌̤</c> character, used to represent breathy voiced.
    /// </summary>
    public static readonly SpeechSymbol BreathyVoiced = new((char)0x0324, true);

    /// <summary>
    /// The Unicode 'combining vertical line below' <c>◌̩</c> character, used to represent syllabic.
    /// </summary>
    public static readonly SpeechSymbol Syllabic = new((char)0x0329, true);

    /// <summary>
    /// The Unicode 'combining inverted breve below' <c>◌̯</c> character, used to represent non-syllabic.
    /// </summary>
    public static readonly SpeechSymbol NonSyllabic = new((char)0x032F, true);

    /// <summary>
    /// The Unicode 'combining tilde' <c>◌̃</c> character, used to represent nasalized.
    /// </summary>
    public static readonly SpeechSymbol Nasalized = new((char)0x0303, true);

    /// <summary>
    /// The Unicode 'combining diaeresis' <c>◌̈</c> character, used to represent centralized.
    /// </summary>
    public static readonly SpeechSymbol Centralized = new((char)0x0308, true);

    /// <summary>
    /// The Unicode 'combining x above' <c>◌̽</c> character, used to represent mid-centralized.
    /// </summary>
    public static readonly SpeechSymbol MidCentralized = new((char)0x033D, true);

    /// <summary>
    /// The Unicode 'combining breve' <c>◌̆</c> character, used to represent extra-short.
    /// </summary>
    public static readonly SpeechSymbol ExtraShort = new((char)0x0306, true);

    /// <summary>
    /// The Unicode 'combining left angle above' <c>◌̚</c> character, used to represent no audible release.
    /// </summary>
    public static readonly SpeechSymbol NoAudibleRelease = new((char)0x031A, true);

    /// <summary>
    /// The Unicode 'modifier letter rhotic hook' <c>◌˞</c> character, used to represent rhotacized.
    /// </summary>
    public static readonly SpeechSymbol Rhotacized = new((char)0x02DE, true);

    /// <summary>
    /// The Unicode 'modifier letter small l' <c>ˡ</c> character, used to represent lateral release.
    /// </summary>
    public static readonly SpeechSymbol LateralRelease = new((char)0x02E1, true);

    /// <summary>
    /// The Unicode 'superscript latin small letter n' <c>ⁿ</c> character, used to represent nasal release.
    /// </summary>
    public static readonly SpeechSymbol NasalRelease = new((char)0x207F, true);

    /// <summary>
    /// The Unicode 'modifier letter small w' <c>ʷ</c> character, used to represent labialized.
    /// </summary>
    public static readonly SpeechSymbol Labialized = new((char)0x02B7, true);

    /// <summary>
    /// The Unicode 'modifier letter small j' <c>ʲ</c> character, used to represent palatalized.
    /// </summary>
    public static readonly SpeechSymbol Palatalized = new((char)0x02B2, true);

    /// <summary>
    /// The Unicode 'modifier letter small gamma' <c>ˠ</c> character, used to represent velarized.
    /// </summary>
    public static readonly SpeechSymbol Velarized = new((char)0x02E0, true);

    /// <summary>
    /// The Unicode 'modifier letter small reversed glottal stop' <c>ˤ</c> character, used to represent pharyngealized.
    /// </summary>
    public static readonly SpeechSymbol Pharyngealized = new((char)0x02E4, true);

    /// <summary>
    /// The Unicode 'modifier letter small h' <c>ʰ</c> character, used to represent aspirated.
    /// </summary>
    public static readonly SpeechSymbol Aspirated = new((char)0x02B0, true);

    /// <summary>
    /// The Unicode 'modifier letter apostrophe' <c>ʼ</c> character, used to represent ejective.
    /// </summary>
    public static readonly SpeechSymbol Ejective = new((char)0x02BC, true);

    /// <summary>
    /// The length marker, represented by <c>ː</c> (U+02D0: modifier letter triangular colon).
    /// </summary>
    public static readonly SpeechSymbol Long = new((char)0x02D0, true);

    /// <summary>
    /// The half-length marker, represented by <c>ˑ</c> (U+02D1: modifier letter half triangular colon).
    /// </summary>
    public static readonly SpeechSymbol HalfLong = new((char)0x02D1, true);

    /// <summary>
    /// The tie bar, a type of diacritic, represented by the symbol <c>͡</c> (U+0361: combining double inverted breve).
    /// It is used to represent double articulation (e.g. [k͡p]), affricates (e.g. [t͡ʃ]) or prenasalized
    /// consonants (e.g. [m͡b]) in the IPA.
    /// </summary>
    public static readonly SpeechSymbol TieBar = new((char)0x0361, true);

    /// <summary>
    /// The Unicode 'modifier letter vertical line' <c>ˈ</c> character, used to represent primary stress.
    /// </summary>
    public static readonly SpeechSymbol PrimaryStress = new((char)0x02C8, true);

    /// <summary>
    /// The Unicode 'modifier letter low vertical line' <c>ˌ</c> character, used to represent secondary stress.
    /// </summary>
    public static readonly SpeechSymbol SecondaryStress = new((char)0x02CC, true);

    /// <summary>
    /// The Unicode 'modifier letter extra-high tone bar' <c>˥</c> character, used to represent extra high tone.
    /// </summary>
    public static readonly SpeechSymbol ExtraHighTone = new((char)0x02E5, true);

    /// <summary>
    /// The Unicode 'modifier letter high tone bar' <c>˦</c> character, used to represent high tone.
    /// </summary>
    public static readonly SpeechSymbol HighTone = new((char)0x02E6, true);

    /// <summary>
    /// The Unicode 'modifier letter mid tone bar' <c>˧</c> character, used to represent mid tone.
    /// </summary>
    public static readonly SpeechSymbol MidTone = new((char)0x02E7, true);

    /// <summary>
    /// The Unicode 'modifier letter low tone bar' <c>˨</c> character, used to represent low tone.
    /// </summary>
    public static readonly SpeechSymbol LowTone = new((char)0x02E8, true);

    /// <summary>
    /// The Unicode 'modifier letter extra-low tone bar' <c>˩</c> character, used to represent extra low tone.
    /// </summary>
    public static readonly SpeechSymbol ExtraLowTone = new((char)0x02E9, true);

    /// <summary>
    /// The Unicode 'modifier letter raised up arrow' <c>ꜛ</c> character, used to represent upstep.
    /// </summary>
    public static readonly SpeechSymbol Upstep = new((char)0xA71B, true);

    /// <summary>
    /// The Unicode 'modifier letter raised down arrow' <c>ꜜ</c> character, used to represent downstep.
    /// </summary>
    public static readonly SpeechSymbol Downstep = new((char)0xA71C, true);

    /// <summary>
    /// The Unicode 'upwards arrow' <c>↑</c> character, used to represent global rise.
    /// </summary>
    public static readonly SpeechSymbol GlobalRiseUp = new((char)0x2191, true);

    /// <summary>
    /// The Unicode 'downwards arrow' <c>↓</c> character, used to represent global fall.
    /// </summary>
    public static readonly SpeechSymbol GlobalFallDown = new((char)0x2193, true);

    /// <summary>
    /// The Unicode 'north east arrow' <c>↗</c> character, used to represent global rise.
    /// </summary>
    public static readonly SpeechSymbol GlobalRiseUpRight = new((char)0x2197, true);

    /// <summary>
    /// The Unicode 'south east arrow' <c>↘</c> character, used to represent global fall.
    /// </summary>
    public static readonly SpeechSymbol GlobalFallDownRight = new((char)0x2198, true);

    /// <summary>
    /// The Unicode space <c> </c> (U+0020), used to represent a word break.
    /// </summary>
    public static readonly SpeechSymbol WordBreak = new((char)0x0020, true);

    /// <summary>
    /// The Unicode full stop <c>.</c> (U+002E), used to represent a syllable break.
    /// </summary>
    public static readonly SpeechSymbol SyllableBreak = new((char)0x002E, true);

    /// <summary>
    /// The Unicode 'vertical line' <c>|</c> character, used to represent minor group break (foot).
    /// </summary>
    public static readonly SpeechSymbol MinorGroupBreakFoot = new((char)0x007C, true);

    /// <summary>
    /// The Unicode 'double vertical line' <c>‖</c> character, used to represent major group break (intonation).
    /// </summary>
    public static readonly SpeechSymbol MajorGroupBreakIntonation = new((char)0x2016, true);

    /// <summary>
    /// The Unicode 'undertie' <c>‿</c> character, used to represent linking (absence of a break).
    /// </summary>
    public static readonly SpeechSymbol LinkingAbsenceOfABreak = new((char)0x203F, true);

    // --------------------------------------------------------------------------------------------
    // Additional characters for valid-IPA with Unicode encodings

    /// <summary>
    /// The Unicode 'combining ring above' <c>◌̊</c> character, used to represent voiceless (above).
    /// </summary>
    public static readonly SpeechSymbol VoicelessAlt = new((char)0x030A, true);

    /// <summary>
    /// The Unicode 'latin small letter g' <c>g</c> character, used to represent voiced velar plosive (alt).
    /// </summary>
    public static readonly SpeechSymbol VoicedVelarPlosiveAlt = new((char)0x0067, true);

    /// <summary>
    /// The Unicode 'combining double acute accent' <c>◌̋</c> character, used to represent extra high tone (alt).
    /// </summary>
    public static readonly SpeechSymbol ExtraHighToneAlt = new((char)0x030B, true);

    /// <summary>
    /// The Unicode 'combining acute accent' <c>◌́</c> character, used to represent high tone.
    /// </summary>
    public static readonly SpeechSymbol HighToneAlt = new((char)0x0301, true);

    /// <summary>
    /// The Unicode 'combining macron' <c>◌̄</c> character, used to represent mid tone.
    /// </summary>
    public static readonly SpeechSymbol MidToneAlt = new((char)0x0304, true);

    /// <summary>
    /// The Unicode 'combining grave accent' <c>◌̀</c> character, used to represent low tone.
    /// </summary>
    public static readonly SpeechSymbol LowToneAlt = new((char)0x0300, true);

    /// <summary>
    /// The Unicode 'combining double grave accent' <c>◌̏</c> character, used to represent extra low tone.
    /// </summary>
    public static readonly SpeechSymbol ExtraLowToneAlt = new((char)0x030F, true);

    /// <summary>
    /// The Unicode 'combining circumflex accent' <c>◌̂</c> character, used to represent falling.
    /// </summary>
    public static readonly SpeechSymbol Falling = new((char)0x0302, true);

    /// <summary>
    /// The Unicode 'combining caron' <c>◌̌</c> character, used to represent rising.
    /// </summary>
    public static readonly SpeechSymbol Rising = new((char)0x030C, true);

    /// <summary>
    /// The Unicode 'combining macron-acute' <c>◌᷄</c> character, used to represent high rising.
    /// </summary>
    public static readonly SpeechSymbol HighRising = new((char)0x1DC4, true);

    /// <summary>
    /// The Unicode 'combining grave-macron' <c>◌᷅</c> character, used to represent low rising.
    /// </summary>
    public static readonly SpeechSymbol LowRising = new((char)0x1DC5, true);

    /// <summary>
    /// The Unicode 'combining macron-grave' <c>◌᷆</c> character, used to represent low falling.
    /// </summary>
    public static readonly SpeechSymbol LowFalling = new((char)0x1DC6, true);

    /// <summary>
    /// The Unicode 'combining acute-macron' <c>◌᷇</c> character, used to represent high falling.
    /// </summary>
    public static readonly SpeechSymbol HighFalling = new((char)0x1DC7, true);

    /// <summary>
    /// The Unicode 'combining grave-acute-grave' <c>◌᷈</c> character, used to represent rising-falling.
    /// </summary>
    public static readonly SpeechSymbol RisingFalling = new((char)0x1DC8, true);

    /// <summary>
    /// The Unicode 'combining acute-grave-acute' <c>◌᷉</c> character, used to represent falling-rising.
    /// </summary>
    public static readonly SpeechSymbol FallingRising = new((char)0x1DC9, true);

    /// <summary>
    /// The Unicode 'combining double breve below' <c>◌͜</c> character, used to represent tie bar (below).
    /// </summary>
    public static readonly SpeechSymbol TieBarBelow = new((char)0x035C, true);

    private static readonly FrozenDictionary<char, SpeechSymbol> s_equivalenceMappings = new Dictionary<char, SpeechSymbol>()
    {
        { 'g', VoicedVelarPlosive },            // Latin g (U+0067) to voiced velar plosive (U+0261)
        { '\'', Ejective },                     // Apostrophe (U+0027) to modifier letter apostrophe (U+02BC)
        { '!', VoicelessPostalveolarClick }     // Exclamation mark (U+0021) to voiceless postalveolar click (U+01C3)
    }
    .ToFrozenDictionary();

    /// <summary>
    /// Characters allowed for strict IPA.
    /// </summary>
    private static readonly ImmutableArray<uint> s_strictIpa =
    [
        0x0020,  // space (word break)
        0x002E,  // full stop (syllable break)
        0x0061,  // latin small letter a (open front unrounded)
        0x0062,  // latin small letter b (voiced bilabial plosive)
        0x0063,  // latin small letter c (voiceless palatal plosive)
        0x0064,  // latin small letter d (voiced alveolar plosive)
        0x0065,  // latin small letter e (close-mid front unrounded)
        0x0066,  // latin small letter f (voiceless labiodental fricative)
        0x0068,  // latin small letter h (voiceless glottal fricative)
        0x0069,  // latin small letter i (close front unrounded)
        0x006A,  // latin small letter j (voiced palatal approximant)
        0x006B,  // latin small letter k (voiceless velar plosive)
        0x006C,  // latin small letter l (voiced alveolar lateral approximant)
        0x006D,  // latin small letter m (voiced bilabial nasal)
        0x006E,  // latin small letter n (voiced alveolar nasal)
        0x006F,  // latin small letter o (close-mid back rounded)
        0x0070,  // latin small letter p (voiceless bilabial plosive)
        0x0071,  // latin small letter q (voiceless uvular plosive)
        0x0072,  // latin small letter r (voiced alveolar trill)
        0x0073,  // latin small letter s (voiceless alveolar fricative)
        0x0074,  // latin small letter t (voiceless alveolar plosive)
        0x0075,  // latin small letter u (close back rounded)
        0x0076,  // latin small letter v (voiced labiodental fricative)
        0x0077,  // latin small letter w (voiced labial-velar approximant)
        0x0078,  // latin small letter x (voiceless velar fricative)
        0x0079,  // latin small letter y (close front rounded)
        0x007A,  // latin small letter z (voiced alveolar fricative)
        0x007C,  // vertical line (minor group break (foot))
        0x00E6,  // latin small letter ae (raised open front unrounded)
        0x00E7,  // latin small letter c with cedilla (voiceless palatal fricative)
        0x00F0,  // latin small letter eth (voiced dental fricative)
        0x00F8,  // latin small letter o with stroke (close-mid front rounded)
        0x0127,  // latin small letter h with stroke (voiceless pharyngeal fricative)
        0x014B,  // latin small letter eng (voiced velar nasal)
        0x0153,  // latin small ligature oe (open-mid front rounded)
        0x01C0,  // latin letter dental click (voiceless dental click)
        0x01C1,  // latin letter lateral click (voiceless alveolar lateral click)
        0x01C2,  // latin letter alveolar click (voiceless palatoalveolar click)
        0x01C3,  // latin letter retroflex click (voiceless (post)alveolar click)
        0x0250,  // latin small letter turned a (lowered schwa)
        0x0251,  // latin small letter alpha (open back unrounded)
        0x0252,  // latin small letter turned alpha (open back rounded)
        0x0253,  // latin small letter b with hook (voiced bilabial implosive)
        0x0254,  // latin small letter open o (open-mid back rounded)
        0x0255,  // latin small letter c with curl (voiceless alveolo-palatal fricative)
        0x0256,  // latin small letter d with tail (voiced retroflex plosive)
        0x0257,  // latin small letter d with hook (voiced dental/alveolar implosive)
        0x0258,  // latin small letter reversed e (close-mid central unrounded)
        0x0259,  // latin small letter schwa (mid-central schwa)
        0x025B,  // latin small letter open e (open-mid front unrounded)
        0x025C,  // latin small letter reversed open e (open-mid central unrounded)
        0x025E,  // latin small letter closed reversed open e (open-mid central rounded)
        0x025F,  // latin small letter dotless j with stroke (voiced palatal plosive)
        0x0260,  // latin small letter g with hook (voiced velar implosive)
        0x0261,  // latin small letter script g (voiced velar plosive)
        0x0262,  // latin letter small capital g (voiced uvular plosive)
        0x0263,  // latin small letter gamma (voiced velar fricative)
        0x0264,  // latin small letter rams horn (close-mid back unrounded)
        0x0265,  // latin small letter turned h (voiced labial-palatal approximant)
        0x0266,  // latin small letter h with hook (voiced glottal fricative)
        0x0267,  // latin small letter heng with hook (simultaneous voiceless postalveolar+velar fricative)
        0x0268,  // latin small letter i with stroke (close central unrounded)
        0x026A,  // latin letter small capital i (lax close front unrounded)
        0x026C,  // latin small letter l with belt (voiceless alveolar lateral fricative)
        0x026D,  // latin small letter l with retroflex hook (voiced retroflex lateral approximant)
        0x026E,  // latin small letter lezh (voiced alveolar lateral fricative)
        0x026F,  // latin small letter turned m (close back unrounded)
        0x0270,  // latin small letter turned m with long leg (voiced velar approximant)
        0x0271,  // latin small letter m with hook (voiced labiodental nasal)
        0x0272,  // latin small letter n with left hook (voiced palatal nasal)
        0x0273,  // latin small letter n with retroflex hook (voiced retroflex nasal)
        0x0274,  // latin letter small capital n (voiced uvular nasal)
        0x0275,  // latin small letter barred o (close-mid central rounded)
        0x0276,  // latin letter small capital oe (open front rounded)
        0x0278,  // latin small letter phi (voiceless bilabial fricative)
        0x0279,  // latin small letter turned r (voiced alveolar approximant)
        0x027A,  // latin small letter turned r with long leg (voiced alveolar lateral flap)
        0x027B,  // latin small letter turned r with hook (voiced retroflex approximant)
        0x027D,  // latin small letter r with tail (voiced retroflex tap)
        0x027E,  // latin small letter r with fishhook (voiced alveolar tap)
        0x0280,  // latin letter small capital r (voiced uvular trill)
        0x0281,  // latin letter small capital inverted r (voiced uvular fricative)
        0x0282,  // latin small letter s with hook (voiceless retroflex fricative)
        0x0283,  // latin small letter esh (voiceless postalveolar fricative)
        0x0284,  // latin small letter dotless j with stroke and hook (voiced palatal implosive)
        0x0288,  // latin small letter t with retroflex hook (voiceless retroflex plosive)
        0x0289,  // latin small letter u bar (close central rounded)
        0x028A,  // latin small letter upsilon (lax close back rounded)
        0x028B,  // latin small letter v with hook (voiced labiodental approximant)
        0x028C,  // latin small letter turned v (open-mid back unrounded)
        0x028D,  // latin small letter turned w (voiceless labial-velar fricative)
        0x028E,  // latin small letter turned y (voiced palatal lateral approximant)
        0x028F,  // latin letter small capital y (lax close front rounded)
        0x0290,  // latin small letter z with retroflex hook (voiced retroflex fricative)
        0x0291,  // latin small letter z with curl (voiced alveolo-palatal fricative)
        0x0292,  // latin small letter ezh (voiced postalveolar fricative)
        0x0294,  // latin letter glottal stop (voiceless glottal plosive)
        0x0295,  // latin letter pharyngeal voiced fricative (voiced pharyngeal fricative)
        0x0298,  // latin letter bilabial click (voiceless bilabial click)
        0x0299,  // latin letter small capital b (voiced bilabial trill)
        0x029B,  // latin letter small capital g with hook (voiced uvular implosive)
        0x029C,  // latin letter small capital h (voiceless epiglottal fricative)
        0x029D,  // latin small letter j with crossed tail (voiced palatal fricative)
        0x029F,  // latin letter small capital l (voiced velar lateral approximant)
        0x02A1,  // latin letter glottal stop with stroke (epiglottal plosive)
        0x02A2,  // latin letter reversed glottal stop with stroke (voiced epiglottal fricative)
        0x02B0,  // modifier letter small h (aspirated)
        0x02B2,  // modifier letter small j (palatalized)
        0x02B7,  // modifier letter small w (labialized)
        0x02BC,  // modifier letter apostrophe (ejective)
        0x02C8,  // modifier letter vertical line (primary stress)
        0x02CC,  // modifier letter low vertical line (secondary stress)
        0x02D0,  // modifier letter triangular colon (long)
        0x02D1,  // modifier letter half triangular colon (half-long)
        0x02DE,  // modifier letter rhotic hook (rhotacized)
        0x02E0,  // modifier letter small gamma (velarized)
        0x02E1,  // modifier letter small l (lateral release)
        0x02E4,  // modifier letter small reversed glottal stop (pharyngealized)
        0x02E5,  // modifier letter extra-high tone bar (extra high tone)
        0x02E6,  // modifier letter high tone bar (high tone)
        0x02E7,  // modifier letter mid tone bar (mid tone)
        0x02E8,  // modifier letter low tone bar (low tone)
        0x02E9,  // modifier letter extra-low tone bar (extra low tone)
        0x0303,  // combining tilde (nasalized)
        0x0306,  // combining breve (extra-short)
        0x0308,  // combining diaeresis (centralized)
        0x0318,  // combining left tack below (advanced tongue root)
        0x0319,  // combining right tack below (retracted tongue root)
        0x031A,  // combining left angle above (no audible release)
        0x031C,  // combining left half ring below (less rounded)
        0x031D,  // combining up tack below (raised)
        0x031E,  // combining down tack below (lowered)
        0x031F,  // combining plus sign below (advanced)
        0x0320,  // combining minus sign below (retracted)
        0x0324,  // combining diaeresis below (breathy voiced)
        0x0325,  // combining ring below (voiceless)
        0x0329,  // combining vertical line below (syllabic)
        0x032A,  // combining bridge below (dental)
        0x032C,  // combining caron below (voiced)
        0x032F,  // combining inverted breve below (non-syllabic)
        0x0330,  // combining tilde below (creaky voiced)
        0x0334,  // combining tilde overlay (velarized or pharyngealized)
        0x0339,  // combining right half ring below (more rounded)
        0x033A,  // combining inverted bridge below (apical)
        0x033B,  // combining square below (laminal)
        0x033C,  // combining seagull below (linguolabial)
        0x033D,  // combining x above (mid-centralized)
        0x0361,  // combining double inverted breve (tie bar)
        0x03B2,  // greek small letter beta (voiced bilabial fricative)
        0x03B8,  // greek small letter theta (voiceless dental fricative)
        0x03C7,  // greek small letter chi (voiceless uvular fricative)
        0x2016,  // double vertical line (major group break (intonation))
        0x203F,  // undertie (linking (absence of a break))
        0x207F,  // superscript latin small letter n (nasal release)
        0x2191,  // upwards arrow (global rise)
        0x2193,  // downwards arrow (global fall)
        0x2197,  // north east arrow (global rise)
        0x2198,  // south east arrow (global fall)
        0x2C71,  // latin small letter v with right hook (voiced labiodental tap)
        0xA71B,  // modifier letter raised up arrow (upstep)
        0xA71C,  // modifier letter raised down arrow (downstep)
    ];

    /// <summary>
    /// Characters (in addition to strict) allowed for valid IPA.
    /// </summary>
    private static readonly ImmutableArray<uint> s_validIpa =
    [
        0x0067,  // latin small letter g (voiced velar plosive)
        0x0300,  // combining grave accent (low tone)
        0x0301,  // combining acute accent (high tone)
        0x0302,  // combining circumflex accent (falling)
        0x0304,  // combining macron (mid tone)
        0x030A,  // combining ring above (voiceless (above))
        0x030B,  // combining double acute accent (extra high tone)
        0x030C,  // combining caron (rising)
        0x030F,  // combining double grave accent (extra low tone)
        0x035C,  // combining double breve below (tie bar (below))
        0x1DC4,  // combining macron-acute (high rising)
        0x1DC5,  // combining grave-macron (low rising)
        0x1DC6,  // combining macron-grave (low falling)
        0x1DC7,  // combining acute-macron (high falling)
        0x1DC8,  // combining grave-acute-grave (rising-falling)
        0x1DC9,  // combining acute-grave-acute (falling-rising)
    ];

    private static readonly ImmutableArray<uint> s_bilabialConsonants =
    [
        0x0070, // 'p' Voiceless bilabial plosive
        0x0062, // 'b' Voiced bilabial plosive
        0x006D, // 'm' Bilabial nasal
        0x0299, // 'ʙ' Bilabial trill
        0x0278, // 'ɸ' Voiceless bilabial fricative
        0x03B2, // 'β' Voiced bilabial fricative
    ];

    private static readonly ImmutableArray<uint> s_labiodentalConsonants =
    [
        0x0066, // 'f' Voiceless labiodental fricative
        0x0076, // 'v' Voiced labiodental fricative
        0x0271, // 'ɱ' Labiodental nasal
        0x2C71, // 'ⱱ' Labiodental flap
        0x028B, // 'ʋ' Labiodental approximant
    ];

    private static readonly ImmutableArray<uint> s_dentalConsonants =
    [
        0x03B8, // 'θ' Voiceless dental fricative
        0x00F0, // 'ð' Voiced dental fricative
    ];

    private static readonly ImmutableArray<uint> s_alveolarConsonants =
    [
        0x0074, // 't' Voiceless alveolar plosive
        0x0064, // 'd' Voiced alveolar plosive
        0x006E, // 'n' Alveolar nasal
        0x0072, // 'r' Alveolar trill
        0x027E, // 'ɾ' Alveolar tap
        0x0073, // 's' Voiceless alveolar fricative
        0x007A, // 'z' Voiced alveolar fricative
        0x0279, // 'ɹ' Alveolar approximant
        0x026C, // 'ɬ' Voiceless alveolar lateral fricative
        0x026E, // 'ɮ' Voiced alveolar lateral fricative
        0x006C, // 'l' Alveolar lateral approximant
    ];

    private static readonly ImmutableArray<uint> s_postalveolarConsonants =
    [
        0x0283, // 'ʃ' Voiceless postalveolar fricative
        0x0292, // 'ʒ' Voiced postalveolar fricative
        0x027D, // 'ɽ' Retroflex flap, often considered postalveolar or retroflex
    ];

    private static readonly ImmutableArray<uint> s_retroflexConsonants =
    [
        0x0288, // 'ʈ' Voiceless retroflex plosive
        0x0256, // 'ɖ' Voiced retroflex plosive
        0x0273, // 'ɳ' Retroflex nasal
        0x027D, // 'ɽ' Retroflex flap
        0x0282, // 'ʂ' Voiceless retroflex fricative
        0x0290, // 'ʐ' Voiced retroflex fricative
        0x027B, // 'ɻ' Retroflex approximant
        0x026D, // 'ɭ' Retroflex lateral approximant
    ];

    private static readonly ImmutableArray<uint> s_palatalConsonants =
    [
        0x0063, // 'c' Voiceless palatal plosive
        0x025F, // 'ɟ' Voiced palatal plosive
        0x0272, // 'ɲ' Palatal nasal
        0x00E7, // 'ç' Voiceless palatal fricative
        0x029D, // 'ʝ' Voiced palatal fricative
        0x0255, // 'ɕ' Voiceless alveolo-palatal fricative
        0x0291, // 'ʑ' Voiced alveolo-palatal fricative
        0x006A, // 'j' Palatal approximant
        0x028E, // 'ʎ' Palatal lateral approximant
    ];

    private static readonly ImmutableArray<uint> s_velarConsonants =
    [
        0x006B, // 'k' Voiceless velar plosive
        0x0261, // 'ɡ' Voiced velar plosive
        0x014B, // 'ŋ' Velar nasal
        0x0078, // 'x' Voiceless velar fricative
        0x0263, // 'ɣ' Voiced velar fricative
        0x0270, // 'ɰ' Velar approximant
        0x029F, // 'ʟ' Velar lateral approximant
    ];

    private static readonly ImmutableArray<uint> s_uvularConsonants =
    [
        0x0071, // 'q' Voiceless uvular plosive
        0x0262, // 'ɢ' Voiced uvular plosive
        0x0274, // 'ɴ' Uvular nasal
        0x0281, // 'ʁ' Voiced uvular fricative
        0x03C7, // 'χ' Voiceless uvular fricative
        0x029B, // 'ʛ' Voiced uvular implosive
        0x0280, // 'ʀ' Uvular trill
    ];

    private static readonly ImmutableArray<uint> s_pharyngealConsonants =
    [
        0x0295, // 'ʕ' Voiced pharyngeal fricative
        0x0127, // 'ħ' Voiceless pharyngeal fricative
    ];

    private static readonly ImmutableArray<uint> s_glottalConsonants =
    [
        0x0294, // 'ʔ' Voiceless glottal plosive (glottal stop)
        0x0068, // 'h' Voiceless glottal fricative
        0x0266, // 'ɦ' Voiced glottal fricative
    ];

    private static readonly ImmutableArray<uint> s_clicksConsonants =
    [
        0x0298, // 'ʘ' Bilabial click
        0x01C0, // 'ǀ' Dental click
        0x01C3, // 'ǃ' (Post)Alveolar click
        0x01C2, // 'ǂ' Palatoalveolar click
        0x01C1, // 'ǁ' Alveolar lateral click
    ];

    private static readonly ImmutableArray<uint> s_voicedImplosivesConsonants =
    [
        0x0253, // 'ɓ' Voiced bilabial implosive
        0x0257, // 'ɗ' Voiced dental/alveolar implosive
        0x0284, // 'ʄ' Voiced palatal implosive
        0x0260, // 'ɠ' Voiced velar implosive
        0x029B, // 'ʛ' Voiced uvular implosive
    ];

    private static readonly ImmutableArray<uint> s_frontVowels =
    [
        0x0069, // 'i' Close front unrounded vowel
        0x0079, // 'y' Close front rounded vowel
        0x026A, // 'ɪ' Near-close near-front unrounded vowel
        0x028F, // 'ʏ' Near-close near-front rounded vowel
        0x0065, // 'e' Close-mid front unrounded vowel
        0x00F8, // 'ø' Close-mid front rounded vowel
        0x025B, // 'ɛ' Open-mid front unrounded vowel
        0x0153, // 'œ' Open-mid front rounded vowel
        0x00E6, // 'æ' Near-open front unrounded vowel
        0x0061, // 'a' Open front unrounded vowel
        0x0276  // 'ɶ' Open front rounded vowel
    ];

    private static readonly ImmutableArray<uint> s_centralVowels =
    [
        0x0268, // 'ɨ' Close central unrounded vowel
        0x0289, // 'ʉ' Close central rounded vowel
        0x0258, // 'ɘ' Close-mid central unrounded vowel
        0x0275, // 'ɵ' Close-mid central rounded vowel
        0x0259, // 'ə' Mid-central vowel
        0x025C, // 'ɜ' Open-mid central unrounded vowel
        0x025E, // 'ɞ' Open-mid central rounded vowel
        0x0250, // 'ɐ' Near-open central vowel
    ];

    private static readonly ImmutableArray<uint> s_backVowels =
    [
        0x026F, // 'ɯ' Close back unrounded vowel
        0x0075, // 'u' Close back rounded vowel
        0x028A, // 'ʊ' Near-close near-back rounded vowel
        0x0264, // 'ɤ' Close-mid back unrounded vowel
        0x006F, // 'o' Close-mid back rounded vowel
        0x028C, // 'ʌ' Open-mid back unrounded vowel
        0x0254, // 'ɔ' Open-mid back rounded vowel
        0x0251, // 'ɑ' Open back unrounded vowel
        0x0252  // 'ɒ' Open back rounded vowel
    ];

    private static readonly ImmutableArray<uint> s_otherConsonants =
    [
        0x028D, // 'ʍ' Voiceless labial-velar fricative
        0x0077, // 'w' Voiced labial-velar approximant
        0x0265, // 'ɥ' Voiced labial-palatal approximant
        0x029C, // 'ʜ' voiceless epiglottal fricative
        0x02A1, // 'ʡ' Epiglottal plosive
        0x02A2, // 'ʢ' Voiced epiglottal fricative
        0x0255, // 'ɕ' Voiceless alveolo-palatal fricative
        0x0291, // 'ʑ' Voiced alveolo-palatal fricative
        0x027A, // 'ɺ' Voiced alveolar lateral flap
        0x0267, // 'ɧ' Simultaneous voiceless postalveolar+velar fricative
    ];

    private static readonly ImmutableArray<uint> s_otherSymbols =
    [
        0x028D, // 'ʍ' Voiceless labial-velar fricative
        0x0077, // 'w' Voiced labial-velar approximant
        0x0265, // 'ɥ' Voiced labial-palatal approximant
        0x029C, // 'ʜ' voiceless epiglottal fricative
        0x02A1, // 'ʡ' Epiglottal plosive
        0x02A2, // 'ʢ' Voiced epiglottal fricative
        0x0255, // 'ɕ' Voiceless alveolo-palatal fricative
        0x0291, // 'ʑ' Voiced alveolo-palatal fricative
        0x027A, // 'ɺ' Voiced alveolar lateral flap
        0x0267, // 'ɧ' Simultaneous voiceless postalveolar+velar fricative

        0x0361, // '͡' Tie bar
    ];

    private static readonly ImmutableArray<uint> s_diacritics =
    [
        0x0325, // Voiceless
        0x032C, // Voiced
        0x02B0, // Aspirated
        0x0339, // More rounded
        0x031C, // Less rounded
        0x031F, // Advanced
        0x0320, // Retracted
        0x0308, // Centralized
        0X033D, // Mid-centralized
        0x0329, // Syllabic
        0x032F, // Non-syllabic
        0x02DE, // Rhotacized
        0x0324, // Breathy voiced
        0x0330, // Creaky voiced
        0x033C, // Linguolabial
        0x02B7, // Labialized
        0x02B2, // Palatalized
        0x02E0, // Velarized
        0x02E4, // Pharyngealized
        0x0334, // Velarized or pharyngealized
        0x031D, // Raised
        0x031E, // Lowered
        0x0318, // Advanced tongue root
        0x0319, // Retracted tongue root
        0x032A, // Dental
        0x033A, // Apical
        0x033B, // Laminal
        0x0303, // Nasalized
        0x207F, // Nasal release
        0x02E1, // Lateral release
        0x031A, // No audible release
    ];

    private static readonly ImmutableArray<uint> s_suprasegmentals =
    [
        0x02C8, // Primary stress
        0x02CC, // Secondary stress
        0x02D0, // Length mark (long)
        0x02D1, // Half-length mark
        0x0306, // Extra-short
        0x007C, // Minor (foot) group
        0x2016, // Major (intonation) group
        0x002E, // Syllable break
        0x203F, // Linking (absence of a break)

        // Tone letters

        0x02E5, // Extra-high tone
        0x02E6, // High tone
        0x02E7, // Mid tone
        0x02E8, // Low tone
        0x02E9, // Extra-low tone
        0xA71C, // Downstep
        0xA71B, // Upstep
        0x2191, // Global rise
        0x2197, // Global rise (right)
        0x2193, // Global fall
        0x2198, // Global fall (right)
    ];

    private static readonly FrozenSet<uint> s_strictIpaSet = s_strictIpa.ToFrozenSet();

    private static readonly FrozenSet<uint> s_validIpaSet = s_validIpa.ToFrozenSet();

    private static readonly FrozenSet<uint> s_bilabialConsonantsSet = s_bilabialConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_labiodentalConsonantsSet = s_labiodentalConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_dentalConsonantsSet = s_dentalConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_alveolarConsonantsSet = s_alveolarConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_postalveolarConsonantsSet = s_postalveolarConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_retroflexConsonantsSet = s_retroflexConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_palatalConsonantsSet = s_palatalConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_velarConsonantsSet = s_velarConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_uvularConsonantsSet = s_uvularConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_pharyngealConsonantsSet = s_pharyngealConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_glottalConsonantsSet = s_glottalConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_pulmonicConsonantsSet =
        s_bilabialConsonants
        .Union(s_labiodentalConsonants)
        .Union(s_dentalConsonants)
        .Union(s_alveolarConsonants)
        .Union(s_postalveolarConsonants)
        .Union(s_retroflexConsonants)
        .Union(s_palatalConsonants)
        .Union(s_velarConsonants)
        .Union(s_uvularConsonants)
        .Union(s_pharyngealConsonants)
        .Union(s_glottalConsonants)
        // The uvular consonants include an implosive, 'ʛ', which is not pulmonic.
        .Except(s_voicedImplosivesConsonants)
        .ToFrozenSet();

    private static readonly FrozenSet<uint> s_clicksConsonantsSet = s_clicksConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_voicedImplosivesConsonantsSet = s_voicedImplosivesConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_nonPulmonicConsonantsSet =
        s_clicksConsonants
        .Union(s_voicedImplosivesConsonants)
        .ToFrozenSet();

    private static readonly FrozenSet<uint> s_otherConsonantsSet = s_otherConsonants.ToFrozenSet();

    private static readonly FrozenSet<uint> s_consonantsSet =
        s_bilabialConsonants
        .Union(s_labiodentalConsonants)
        .Union(s_dentalConsonants)
        .Union(s_alveolarConsonants)
        .Union(s_postalveolarConsonants)
        .Union(s_retroflexConsonants)
        .Union(s_palatalConsonants)
        .Union(s_velarConsonants)
        .Union(s_uvularConsonants)
        .Union(s_pharyngealConsonants)
        .Union(s_glottalConsonants)
        .Union(s_clicksConsonants)
        .Union(s_voicedImplosivesConsonants)
        .Union(s_otherConsonants)
        .ToFrozenSet();

    private static readonly FrozenSet<uint> s_frontVowelsSet = s_frontVowels.ToFrozenSet();

    private static readonly FrozenSet<uint> s_centralVowelsSet = s_centralVowels.ToFrozenSet();

    private static readonly FrozenSet<uint> s_backVowelsSet = s_backVowels.ToFrozenSet();

    private static readonly FrozenSet<uint> s_vowelsSet =
        s_frontVowels
        .Union(s_centralVowels)
        .Union(s_backVowels)
        .ToFrozenSet();

    private static readonly FrozenSet<uint> s_consonantsAndVowelsSet =
        s_consonantsSet
        .Union(s_vowelsSet)
        .ToFrozenSet();

    private static readonly FrozenSet<uint> s_diacriticsSet = s_diacritics.ToFrozenSet();

    private static readonly FrozenSet<uint> s_suprasegmentalsSet = s_suprasegmentals.ToFrozenSet();

    private static readonly FrozenSet<uint> s_otherSymbolsSet = s_otherSymbols.ToFrozenSet();

    /// <summary>
    /// Gets a set of Unicode values for all strict-IPA characters.
    /// </summary>
    public static IReadOnlySet<uint> StrictIpa => s_strictIpaSet;

    /// <summary>
    /// Gets a set of Unicode values for additional characters allowed by valid-IPA
    /// (beyond the strict-IPA set).
    /// </summary>
    public static IReadOnlySet<uint> ValidIpa => s_validIpaSet;

    /// <summary>
    /// Gets a set of Unicode values for the bilabial consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> BilabialConsonants => s_bilabialConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the labiodental consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> LabiodentalConsonants => s_labiodentalConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the dental consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> DentalConsonants => s_dentalConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the alveolar consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> AlveolarConsonants => s_alveolarConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the postalveolar consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> PostalveolarConsonants => s_postalveolarConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the retroflex consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> RetroflexConsonants => s_retroflexConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the palatal consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> PalatalConsonants => s_palatalConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the velar consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> VelarConsonants => s_velarConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the uvular consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> UvularConsonants => s_uvularConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the pharyngeal consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> PharyngealConsonants => s_pharyngealConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for all of the glottal consonant symbols
    /// in the International Phonetic Alphabet.
    /// </summary>
    public static IReadOnlySet<uint> GlottalConsonants => s_glottalConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for all of the pulmonic consonant symbols
    /// in the International Phonetic Alphabet.
    /// </summary>
    public static IReadOnlySet<uint> PulmonicConsonants => s_pulmonicConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the click consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> ClicksConsonants => s_clicksConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the voiced implosive consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> VoicedImplosivesConsonants => s_voicedImplosivesConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for consonant symbols that are not grouped as pulmonic
    /// or non-pulmonic on the IPA chart, but rather included in 'other symbols'.
    /// </summary>
    public static IReadOnlySet<uint> OtherConsonants => s_otherConsonantsSet;

    /// <summary>
    /// Gets the Unicode values for consonant symbols, including the IPA chart's 'other symbols'.
    /// Ejectives require a plosive or affricate followed by an apostrophe, so they have no separate
    /// symbol in this set.
    /// </summary>
    public static IReadOnlySet<uint> Consonants => s_consonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for all of the non-pulmonic consonant symbols
    /// in the International Phonetic Alphabet. Ejectives require multiple symbols, so they have
    /// no separate symbol in this set.
    /// </summary>
    public static IReadOnlySet<uint> NonPulmonicConsonants => s_nonPulmonicConsonantsSet;

    /// <summary>
    /// Gets a set of Unicode values for the front vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> FrontVowels => s_frontVowelsSet;

    /// <summary>
    /// Gets a set of Unicode values for the central vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> CentralVowels => s_centralVowelsSet;

    /// <summary>
    /// Gets a set of Unicode values for the back vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> BackVowels => s_backVowelsSet;

    /// <summary>
    /// Gets a set of Unicode values for all vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> Vowels => s_vowelsSet;

    /// <summary>
    /// Gets a set of Unicode values for all consonant and vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> ConsonantsAndVowels => s_consonantsAndVowelsSet;

    /// <summary>
    /// Gets a set of Unicode values for the diacritic symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> Diacritics => s_diacriticsSet;

    /// <summary>
    /// Gets a set of Unicode values for the suprasegmental symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> Suprasegmentals => s_suprasegmentalsSet;

    /// <summary>
    /// Gets a set of Unicode values for the IPA 'other symbols' category (symbols that
    /// are not consonants, vowels, diacritics or suprasegmentals).
    /// </summary>
    public static IReadOnlySet<uint> OtherSymbols => s_otherSymbolsSet;
}

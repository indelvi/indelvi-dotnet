// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

// Adapted from https://github.com/unicode-cookbook/cookbook: the documentation and definitions of the
// 'strict' and 'valid' character sets, from Steven Moran & Michael Cysouw. 2018. The Unicode Cookbook for
// Linguists: Managing writing systems using orthography profiles (Translation and Multilingual Natural
// Language Processing 10). Berlin: Language Science Press. https://langsci-press.org/catalog/book/176
// Copyright (c) 2018 Steven Moran and Michael Cysouw. Licensed under the Creative Commons Attribution 4.0
// International License. See THIRD-PARTY-NOTICES.txt.

using System.Buffers;
using System.Collections.Frozen;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Hashing;
using Axiotypic.Values;
using Indelvi.Speech.Serialization;

namespace Indelvi.Speech;

/// <summary>
/// A symbol used to represent the sounds of language.
/// </summary>
[ComparableValue(RejectDefault = true, TryFormatDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonStringSpeechSymbolConverter))]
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
    /// <paramref name="value"/> is not in <see cref="StrictIpa"/>.
    /// </exception>
    public SpeechSymbol(char value) : this(value, false)
    {
    }

    /// <summary>Gets whether this symbol has an underlying character.</summary>
    public bool IsInitialized => _value != default;

    /// <summary>Gets the underlying character, or <c>'\0'</c> for an uninitialized symbol.</summary>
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
        value = GetComparisonValue(value, comparison);

        if (IsValidValue(value))
        {
            symbol = new(value, true);
            return true;
        }

        symbol = default;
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
    /// It holds the 161 characters in the data tables that accompany the book. The book's text counts 159, because it
    /// leaves out <see cref="Upstep"/> and <see cref="Downstep"/>.
    /// </remarks>
    public static bool IsStrictIpaSymbol(char c)
    {
        return s_strictIpa.Contains(c);
    }

    /// <summary>
    /// Determines whether the character belongs to <see cref="RecognizedIpa"/>.
    /// </summary>
    /// <remarks>
    /// Alternative encodings can represent the same sound with different code points. This
    /// method checks a single character; it does not normalize a transcription or order diacritics.
    /// </remarks>
    public static bool IsRecognizedIpaSymbol(char c)
    {
        return s_recognizedIpa.Contains(c);
    }

    /// <summary>
    /// Equivalent to <see cref="IsRecognizedIpaSymbol"/>. This includes both strict and alternative encodings.
    /// </summary>
    public static bool IsValidIpaSymbol(char c)
    {
        return IsRecognizedIpaSymbol(c);
    }

    /// <summary>
    /// Determines if all of the characters in the specified sequence are 'strict' IPA characters.
    /// Returns <see langword="true"/> if the sequence is empty. Strict-IPA represents a strongly
    /// constrained subset of IPA geared toward uniqueness of encoding.
    /// </summary>
    /// <param name="chars">The sequence of characters to evaluate.</param>
    /// <returns><see langword="true"/> if all of the characters in the specified sequence are 'strict'
    /// IPA characters or the sequence is empty; otherwise <see langword="false"/>.</returns>
    public static bool AllStrictIpa(ReadOnlySpan<char> chars)
    {
        return !chars.ContainsAnyExcept(s_strictIpaChars);
    }

    /// <summary>
    /// Determines whether all characters in <paramref name="chars"/> belong to <see cref="RecognizedIpa"/>.
    /// Returns <see langword="true"/> if the span is empty.
    /// </summary>
    public static bool AllRecognizedIpa(ReadOnlySpan<char> chars)
    {
        return !chars.ContainsAnyExcept(s_recognizedIpaChars);
    }

    /// <summary>
    /// Equivalent to <see cref="AllRecognizedIpa"/>. This includes both strict and alternative encodings.
    /// </summary>
    public static bool AllValidIpa(ReadOnlySpan<char> chars)
    {
        return AllRecognizedIpa(chars);
    }

    /// <summary>
    /// Determines whether every <see cref="SpeechSymbol"/> in <paramref name="chars"/> is a
    /// consonant or a vowel. Returns <see langword="true"/> if the sequence is empty.
    /// </summary>
    public static bool AllConsonantOrVowel(ReadOnlySpan<SpeechSymbol> chars)
    {
        return AllConsonantOrVowel(SpeechValuesMarshal.AsChars(chars));
    }

    /// <summary>
    /// Determines whether every character in <paramref name="chars"/> is a consonant or a
    /// vowel IPA symbol. Returns <see langword="true"/> if the sequence is empty.
    /// </summary>
    public static bool AllConsonantOrVowel(ReadOnlySpan<char> chars)
    {
        return !chars.ContainsAnyExcept(s_consonantAndVowelChars);
    }

    /// <summary>
    /// Determines whether none of the <see cref="SpeechSymbol"/> values in <paramref name="chars"/>
    /// is a consonant or a vowel. Returns <see langword="true"/> if the sequence is empty.
    /// </summary>
    public static bool NoneConsonantOrVowel(ReadOnlySpan<SpeechSymbol> chars)
    {
        return NoneConsonantOrVowel(SpeechValuesMarshal.AsChars(chars));
    }

    /// <summary>
    /// Determines whether none of the characters in <paramref name="chars"/> is a consonant
    /// or a vowel IPA symbol. Returns <see langword="true"/> if the sequence is empty.
    /// </summary>
    public static bool NoneConsonantOrVowel(ReadOnlySpan<char> chars)
    {
        return !chars.ContainsAny(s_consonantAndVowelChars);
    }

    /// <summary>
    /// Determines whether this <see cref="SpeechSymbol"/> is equal to <paramref name="c"/>
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public bool Equals(char c, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return GetComparisonValue(_value, comparison) == GetComparisonValue(c, comparison);
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents a consonant.
    /// </summary>
    public static bool IsConsonant(SpeechSymbol symbol)
    {
        return s_consonants.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents a diacritic.
    /// </summary>
    public static bool IsDiacritic(SpeechSymbol symbol)
    {
        return s_diacritics.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents a
    /// suprasegmental marker.
    /// </summary>
    public static bool IsSuprasegmental(SpeechSymbol symbol)
    {
        return s_suprasegmentals.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents a vowel.
    /// </summary>
    public static bool IsVowel(SpeechSymbol symbol)
    {
        return s_vowels.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbol"/> represents either a
    /// consonant or a vowel.
    /// </summary>
    public static bool IsConsonantOrVowel(SpeechSymbol symbol)
    {
        return s_consonantsAndVowels.Contains(symbol._value);
    }

    /// <summary>
    /// Determines whether the specified character represents a consonant IPA symbol,
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsConsonant(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_consonants, symbol, comparison);
    }

    /// <summary>
    /// Determines whether the specified character represents a diacritic IPA symbol,
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsDiacritic(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_diacritics, symbol, comparison);
    }

    /// <summary>
    /// Determines whether the specified character represents a suprasegmental IPA symbol,
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsSuprasegmental(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_suprasegmentals, symbol, comparison);
    }

    /// <summary>
    /// Determines whether the specified character represents a vowel IPA symbol,
    /// using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsVowel(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_vowels, symbol, comparison);
    }

    /// <summary>
    /// Determines whether the specified character represents either a consonant or a vowel
    /// IPA symbol, using the specified <paramref name="comparison"/> mode.
    /// </summary>
    public static bool IsConsonantOrVowel(char symbol, SpeechSymbolComparison comparison = SpeechSymbolComparison.Exact)
    {
        return Contains(s_consonantsAndVowels, symbol, comparison);
    }

    // The keyboard letter g is valid IPA and stands for a consonant, but the set of consonants holds only strict IPA.
    internal static bool StandsForConsonant(SpeechSymbol symbol)
    {
        return IsConsonant(symbol) || symbol == VoicedVelarPlosiveAlt;
    }

    private static bool Contains(FrozenSet<uint> symbols, char c, SpeechSymbolComparison comparison)
    {
        return symbols.Contains(GetComparisonValue(c, comparison));
    }

    /// <summary>
    /// Determines whether the character is a valid-IPA character that a comparison of consonants and vowels ignores.
    /// </summary>
    internal static bool IsMark(char c)
    {
        return s_marks.Contains(c);
    }

    // Only a permissive comparison maps keyboard characters to their strict IPA equivalents.
    private static char GetComparisonValue(char c, SpeechSymbolComparison comparison)
    {
        return comparison switch
        {
            SpeechSymbolComparison.Exact => c,
            SpeechSymbolComparison.Permissive => c switch
            {
                'g' => '\u0261',  // voiced velar plosive
                '\'' => '\u02BC', // ejective
                '!' => '\u01C3',  // voiceless postalveolar click
                _ => c,
            },
            _ => ThrowHelper.ThrowArgumentOutOfRangeException<char>(nameof(comparison)),
        };
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }

    /// <summary>Returns the Unicode code point of the symbol as an <see cref="int"/>.</summary>
    /// <exception cref="InvalidOperationException">The symbol is uninitialized.</exception>
    public int ToInt32()
    {
        return (char)this;
    }

    /// <inheritdoc cref="ToInt32"/>
    public static explicit operator int(SpeechSymbol value)
    {
        return value.ToInt32();
    }

    /// <summary>Returns the Unicode code point of the symbol as a <see cref="uint"/>.</summary>
    /// <exception cref="InvalidOperationException">The symbol is uninitialized.</exception>
    public uint ToUInt32()
    {
        return (char)this;
    }

    /// <inheritdoc cref="ToUInt32"/>
    public static explicit operator uint(SpeechSymbol value)
    {
        return value.ToUInt32();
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
    /// The Unicode 'latin small letter j with crossed-tail' <c>ʝ</c> character, used to represent voiced palatal fricative.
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
    /// The tie bar, represented by the symbol <c>͡</c> (U+0361: combining double inverted breve).
    /// It is used to represent double articulation (e.g. [k͡p]), affricates (e.g. [t͡ʃ]) or prenasalized
    /// consonants (e.g. [m͡b]) in the IPA. It joins two letters, so it is not in <see cref="Diacritics"/>.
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

    /// <summary>
    /// Gets a set of Unicode values for the bilabial consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> BilabialConsonants { get; } = ToCodePoints(
    [
        VoicelessBilabialPlosive, // p
        VoicedBilabialPlosive, // b
        VoicedBilabialNasal, // m
        VoicedBilabialTrill, // ʙ
        VoicelessBilabialFricative, // ɸ
        VoicedBilabialFricative, // β
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the labiodental consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> LabiodentalConsonants { get; } = ToCodePoints(
    [
        VoicelessLabiodentalFricative, // f
        VoicedLabiodentalFricative, // v
        VoicedLabiodentalNasal, // ɱ
        VoicedLabiodentalFlap, // ⱱ
        VoicedLabiodentalApproximant, // ʋ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the dental consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> DentalConsonants { get; } = ToCodePoints(
    [
        VoicelessDentalFricative, // θ
        VoicedDentalFricative, // ð
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the alveolar consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> AlveolarConsonants { get; } = ToCodePoints(
    [
        VoicelessAlveolarPlosive, // t
        VoicedAlveolarPlosive, // d
        VoicedAlveolarNasal, // n
        VoicedAlveolarTrill, // r
        VoicedAlveolarTap, // ɾ
        VoicelessAlveolarFricative, // s
        VoicedAlveolarFricative, // z
        VoicedAlveolarApproximant, // ɹ
        VoicelessAlveolarLateralFricative, // ɬ
        VoicedAlveolarLateralFricative, // ɮ
        VoicedAlveolarLateralApproximant, // l
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the postalveolar consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> PostalveolarConsonants { get; } = ToCodePoints(
    [
        VoicelessPostalveolarFricative, // ʃ
        VoicedPostalveolarFricative, // ʒ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the retroflex consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> RetroflexConsonants { get; } = ToCodePoints(
    [
        VoicelessRetroflexPlosive, // ʈ
        VoicedRetroflexPlosive, // ɖ
        VoicedRetroflexNasal, // ɳ
        VoicedRetroflexTap, // ɽ
        VoicelessRetroflexFricative, // ʂ
        VoicedRetroflexFricative, // ʐ
        VoicedRetroflexApproximant, // ɻ
        VoicedRetroflexLateralApproximant, // ɭ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the palatal consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> PalatalConsonants { get; } = ToCodePoints(
    [
        VoicelessPalatalPlosive, // c
        VoicedPalatalPlosive, // ɟ
        VoicedPalatalNasal, // ɲ
        VoicelessPalatalFricative, // ç
        VoicedPalatalFricative, // ʝ
        VoicelessAlveoloPalatalFricative, // ɕ
        VoicedAlveoloPalatalFricative, // ʑ
        VoicedPalatalApproximant, // j
        VoicedPalatalLateralApproximant, // ʎ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the velar consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> VelarConsonants { get; } = ToCodePoints(
    [
        VoicelessVelarPlosive, // k
        VoicedVelarPlosive, // ɡ
        VoicedVelarNasal, // ŋ
        VoicelessVelarFricative, // x
        VoicedVelarFricative, // ɣ
        VoicedVelarApproximant, // ɰ
        VoicedVelarLateralApproximant, // ʟ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the uvular consonant symbols in the IPA. This set includes the implosive ʛ. The
    /// other sets for a place of articulation leave out their implosives.
    /// </summary>
    public static IReadOnlySet<uint> UvularConsonants { get; } = ToCodePoints(
    [
        VoicelessUvularPlosive, // q
        VoicedUvularPlosive, // ɢ
        VoicedUvularNasal, // ɴ
        VoicedUvularFricative, // ʁ
        VoicelessUvularFricative, // χ
        VoicedUvularImplosive, // ʛ
        VoicedUvularTrill, // ʀ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the pharyngeal consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> PharyngealConsonants { get; } = ToCodePoints(
    [
        VoicedPharyngealFricative, // ʕ
        VoicelessPharyngealFricative, // ħ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for all of the glottal consonant symbols
    /// in the International Phonetic Alphabet.
    /// </summary>
    public static IReadOnlySet<uint> GlottalConsonants { get; } = ToCodePoints(
    [
        VoicelessGlottalPlosive, // ʔ
        VoicelessGlottalFricative, // h
        VoicedGlottalFricative, // ɦ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the click consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> ClicksConsonants { get; } = ToCodePoints(
    [
        VoicelessBilabialClick, // ʘ
        VoicelessDentalClick, // ǀ
        VoicelessPostalveolarClick, // ǃ
        VoicelessPalatoalveolarClick, // ǂ
        VoicelessAlveolarLateralClick, // ǁ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the voiced implosive consonant symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> VoicedImplosivesConsonants { get; } = ToCodePoints(
    [
        VoicedBilabialImplosive, // ɓ
        VoicedDentalAlveolarImplosive, // ɗ
        VoicedPalatalImplosive, // ʄ
        VoicedVelarImplosive, // ɠ
        VoicedUvularImplosive, // ʛ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for all of the pulmonic consonant symbols
    /// in the International Phonetic Alphabet.
    /// </summary>
    public static IReadOnlySet<uint> PulmonicConsonants { get; } = FrozenSet.ToFrozenSet(
    [
        .. BilabialConsonants,
        .. LabiodentalConsonants,
        .. DentalConsonants,
        .. AlveolarConsonants,
        .. PostalveolarConsonants,
        .. RetroflexConsonants,
        .. PalatalConsonants,
        .. VelarConsonants,
        // The uvular consonants include an implosive, ʛ, which is not pulmonic.
        .. UvularConsonants.Except(VoicedImplosivesConsonants),
        .. PharyngealConsonants,
        .. GlottalConsonants,
    ]);

    /// <summary>
    /// Gets a set of Unicode values for all of the non-pulmonic consonant symbols
    /// in the International Phonetic Alphabet. Ejectives require multiple symbols, so they have
    /// no separate symbol in this set.
    /// </summary>
    public static IReadOnlySet<uint> NonPulmonicConsonants { get; } = FrozenSet.ToFrozenSet(
    [
        .. ClicksConsonants,
        .. VoicedImplosivesConsonants,
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the consonant symbols that the IPA chart lists under 'other symbols'.
    /// ɕ and ʑ are also in <see cref="PulmonicConsonants"/>.
    /// </summary>
    public static IReadOnlySet<uint> OtherConsonants { get; } = ToCodePoints(
    [
        VoicelessLabialVelarFricative, // ʍ
        VoicedLabialVelarApproximant, // w
        VoicedLabialPalatalApproximant, // ɥ
        VoicelessEpiglottalFricative, // ʜ
        EpiglottalPlosive, // ʡ
        VoicedEpiglottalFricative, // ʢ
        VoicelessAlveoloPalatalFricative, // ɕ
        VoicedAlveoloPalatalFricative, // ʑ
        VoicedAlveolarLateralFlap, // ɺ
        SimultaneousVoicelessPostalveolarVelarFricative, // ɧ
    ]);

    private static readonly FrozenSet<uint> s_consonants = FrozenSet.ToFrozenSet(
    [
        .. PulmonicConsonants,
        .. NonPulmonicConsonants,
        .. OtherConsonants,
    ]);

    /// <summary>
    /// Gets the Unicode values for consonant symbols, including the IPA chart's 'other symbols'.
    /// Ejectives require a plosive or affricate followed by an apostrophe, so they have no separate
    /// symbol in this set.
    /// </summary>
    public static IReadOnlySet<uint> Consonants => s_consonants;

    /// <summary>
    /// Gets a set of Unicode values for the front vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> FrontVowels { get; } = ToCodePoints(
    [
        CloseFrontUnrounded, // i
        CloseFrontRounded, // y
        LaxCloseFrontUnrounded, // ɪ
        LaxCloseFrontRounded, // ʏ
        CloseMidFrontUnrounded, // e
        CloseMidFrontRounded, // ø
        OpenMidFrontUnrounded, // ɛ
        OpenMidFrontRounded, // œ
        RaisedOpenFrontUnrounded, // æ
        OpenFrontUnrounded, // a
        OpenFrontRounded, // ɶ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the central vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> CentralVowels { get; } = ToCodePoints(
    [
        CloseCentralUnrounded, // ɨ
        CloseCentralRounded, // ʉ
        CloseMidCentralUnrounded, // ɘ
        CloseMidCentralRounded, // ɵ
        MidCentralSchwa, // ə
        OpenMidCentralUnrounded, // ɜ
        OpenMidCentralRounded, // ɞ
        LoweredSchwa, // ɐ
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the back vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> BackVowels { get; } = ToCodePoints(
    [
        CloseBackUnrounded, // ɯ
        CloseBackRounded, // u
        LaxCloseBackRounded, // ʊ
        CloseMidBackUnrounded, // ɤ
        CloseMidBackRounded, // o
        OpenMidBackUnrounded, // ʌ
        OpenMidBackRounded, // ɔ
        OpenBackUnrounded, // ɑ
        OpenBackRounded, // ɒ
    ]);

    private static readonly FrozenSet<uint> s_vowels = FrozenSet.ToFrozenSet(
    [
        .. FrontVowels,
        .. CentralVowels,
        .. BackVowels,
    ]);

    /// <summary>
    /// Gets a set of Unicode values for all vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> Vowels => s_vowels;

    private static readonly FrozenSet<uint> s_consonantsAndVowels = FrozenSet.ToFrozenSet(
    [
        .. s_consonants,
        .. s_vowels,
    ]);

    /// <summary>
    /// Gets a set of Unicode values for all consonant and vowel symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> ConsonantsAndVowels => s_consonantsAndVowels;

    private static readonly FrozenSet<uint> s_diacritics = ToCodePoints(
    [
        Voiceless,
        Voiced,
        Aspirated, // ʰ
        MoreRounded,
        LessRounded,
        Advanced,
        Retracted,
        Centralized,
        MidCentralized,
        Syllabic,
        NonSyllabic,
        Rhotacized, // ˞
        BreathyVoiced,
        CreakyVoiced,
        Linguolabial,
        Labialized, // ʷ
        Palatalized, // ʲ
        Velarized, // ˠ
        Pharyngealized, // ˤ
        VelarizedOrPharyngealized,
        Raised,
        Lowered,
        AdvancedTongueRoot,
        RetractedTongueRoot,
        Dental,
        Apical,
        Laminal,
        Nasalized,
        NasalRelease, // ⁿ
        LateralRelease, // ˡ
        NoAudibleRelease,
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the diacritic symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> Diacritics => s_diacritics;

    private static readonly FrozenSet<uint> s_suprasegmentals = ToCodePoints(
    [
        PrimaryStress, // ˈ
        SecondaryStress, // ˌ
        Long, // ː
        HalfLong, // ˑ
        ExtraShort,
        MinorGroupBreakFoot, // |
        MajorGroupBreakIntonation, // ‖
        SyllableBreak, // .
        LinkingAbsenceOfABreak, // ‿
        ExtraHighTone, // ˥
        HighTone, // ˦
        MidTone, // ˧
        LowTone, // ˨
        ExtraLowTone, // ˩
        Downstep, // ꜜ
        Upstep, // ꜛ
        GlobalRiseUp, // ↑
        GlobalRiseUpRight, // ↗
        GlobalFallDown, // ↓
        GlobalFallDownRight, // ↘
    ]);

    /// <summary>
    /// Gets a set of Unicode values for the suprasegmental symbols in the IPA.
    /// </summary>
    public static IReadOnlySet<uint> Suprasegmentals => s_suprasegmentals;

    /// <summary>
    /// Gets a set of Unicode values for the symbols that the IPA chart lists under 'other symbols': the
    /// consonants in <see cref="OtherConsonants"/>, and the tie bar.
    /// </summary>
    public static IReadOnlySet<uint> OtherSymbols { get; } = FrozenSet.ToFrozenSet(
    [
        .. OtherConsonants,
        TieBar.Value,
    ]);

    private static readonly FrozenSet<uint> s_strictIpa = FrozenSet.ToFrozenSet(
    [
        .. s_consonantsAndVowels,
        .. s_diacritics,
        .. s_suprasegmentals,
        TieBar.Value,
        Ejective.Value,
        WordBreak.Value,
    ]);

    /// <summary>
    /// Gets a set of Unicode values for all strict-IPA characters.
    /// </summary>
    public static IReadOnlySet<uint> StrictIpa => s_strictIpa;

    private static readonly FrozenSet<uint> s_alternativeIpa = ToCodePoints(
    [
        VoicedVelarPlosiveAlt, // g
        LowToneAlt,
        HighToneAlt,
        Falling,
        MidToneAlt,
        VoicelessAlt,
        ExtraHighToneAlt,
        Rising,
        ExtraLowToneAlt,
        TieBarBelow,
        HighRising,
        LowRising,
        LowFalling,
        HighFalling,
        RisingFalling,
        FallingRising,
    ]);

    /// <summary>
    /// Gets the Unicode values of alternative IPA encodings, excluding <see cref="StrictIpa"/>.
    /// </summary>
    public static IReadOnlySet<uint> AlternativeIpa => s_alternativeIpa;

    /// <summary>
    /// Gets the same set as <see cref="AlternativeIpa"/>. For the set tested by <see cref="IsValidIpaSymbol"/>,
    /// use <see cref="RecognizedIpa"/>.
    /// </summary>
    public static IReadOnlySet<uint> ValidIpa => AlternativeIpa;

    private static readonly FrozenSet<uint> s_recognizedIpa = s_strictIpa.Union(s_alternativeIpa).ToFrozenSet();

    /// <summary>
    /// Gets the union of <see cref="StrictIpa"/> and <see cref="AlternativeIpa"/>. Only strict symbols can
    /// be passed directly to the constructor.
    /// </summary>
    public static IReadOnlySet<uint> RecognizedIpa => s_recognizedIpa;

    // Search values find a character faster than a set of integers does, one at a time or in a whole span.
    private static readonly SearchValues<char> s_strictIpaChars = ToSearchValues(s_strictIpa);
    private static readonly SearchValues<char> s_recognizedIpaChars = ToSearchValues(s_recognizedIpa);
    private static readonly SearchValues<char> s_consonantAndVowelChars = ToSearchValues(s_consonantsAndVowels);

    // All valid IPA except the consonants, the vowels and the keyboard letter g, which stands for a consonant.
    private static readonly SearchValues<char> s_marks = ToSearchValues(
        s_recognizedIpa.Except([.. s_consonantsAndVowels, VoicedVelarPlosiveAlt.Value]));

    private static FrozenSet<uint> ToCodePoints(IEnumerable<SpeechSymbol> symbols)
    {
        return symbols.Select(static symbol => (uint)symbol.Value).ToFrozenSet();
    }

    private static SearchValues<char> ToSearchValues(IEnumerable<uint> values)
    {
        return SearchValues.Create([.. values.Select(value => (char)value)]);
    }
}

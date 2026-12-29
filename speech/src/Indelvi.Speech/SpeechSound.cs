// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic.Hashing;
using Indelvi.Speech.Serialization;

namespace Indelvi.Speech;

/// <summary>
/// Identifies a speech sound (phone).
/// </summary>
/// <remarks>See <see href="https://en.wikipedia.org/wiki/International_Phonetic_Alphabet"/></remarks>
[JsonConverter(typeof(JsonStringSpeechSoundConverter))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct SpeechSound
    : IEquatable<SpeechSound>,
      ISpanFormattable,
      ISpanParsable<SpeechSound>,
      IUtf8SpanFormattable,
      IRepeatableHash64
{
    private readonly SpeechSymbolSequence _value;

    /// <summary>
    /// The maximum number of <see cref="SpeechSymbol"/> values that a
    /// <see cref="SpeechSound"/> may contain.
    /// </summary>
    public static int MaxLength => 8;

    // Parsing joins at most two characters, c and a cedilla, into one symbol, so longer text is never a sound.
    internal static int MaxCharCountToParse => 2 * MaxLength;

    /// <summary>
    /// An empty <see cref="SpeechSound"/>.
    /// </summary>
    public static readonly SpeechSound Empty;

    /// <summary>
    /// Initializes a new <see cref="SpeechSound"/> from the specified
    /// <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    /// <param name="value">The sequence of symbols that represents the sound.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a
    /// valid <see cref="SpeechSound"/> value.</exception>
    public SpeechSound(SpeechSymbolSequence value) : this(value, false)
    {
    }

    private SpeechSound(SpeechSymbolSequence symbols, bool skipValidation)
    {
        if (!skipValidation)
        {
            EnsureValidValue(symbols);
        }

        _value = symbols;
    }

    /// <summary>
    /// Determines whether the specified <see cref="SpeechSymbolSequence"/> is a valid
    /// <see cref="SpeechSound"/> value (non-empty, no longer than <see cref="MaxLength"/> and
    /// without an uninitialized <see cref="SpeechSymbol"/>).
    /// </summary>
    public static bool IsValidValue(SpeechSymbolSequence value)
    {
        return value.Length > 0
            && value.Length <= MaxLength
            && !value.AsSpan().Contains(default);
    }

    private static void EnsureValidValue(SpeechSymbolSequence value)
    {
        if (!IsValidValue(value))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(value));
            return; // Unreachable
        }
    }

    /// <summary>
    /// Gets the <see cref="SpeechSymbol"/> at the specified index in the sound.
    /// </summary>
    /// <param name="index">The zero-based index of the symbol to return.</param>
    public SpeechSymbol this[int index] => _value[index];

    /// <summary>
    /// Returns an enumerator that iterates over the <see cref="SpeechSymbol"/>
    /// values that make up this sound.
    /// </summary>
    public SpeechSymbolSequence.Enumerator GetEnumerator()
    {
        return _value.GetEnumerator();
    }

    /// <summary>
    /// Gets a value indicating whether this <see cref="SpeechSound"/> contains no symbols.
    /// </summary>
    public bool IsEmpty => _value.IsEmpty;

    /// <summary>
    /// Gets the number of <see cref="SpeechSymbol"/> values in this sound.
    /// </summary>
    public int Length => _value.Length;

    /// <summary>
    /// Returns a read-only view of this sound's underlying symbols as a span of
    /// <see cref="char"/>.
    /// </summary>
    public ReadOnlySpan<char> AsCharSpan()
    {
        return _value.AsCharSpan();
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is SpeechSound ph && Equals(ph);
    }

    /// <inheritdoc/>
    public bool Equals(SpeechSound other)
    {
        return _value.Equals(other._value);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return _value.GetHashCode();
    }

    /// <summary>Attempts to write the default representation to a character span.</summary>
    public bool TryFormat(Span<char> destination, out int charsWritten)
    {
        return TryFormat(destination, out charsWritten, default, null);
    }

    /// <inheritdoc/>
    public bool TryFormat(
        Span<char> destination,
        out int charsWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        return _value.TryFormat(destination, out charsWritten, format, provider);
    }

    /// <summary>Attempts to write the default representation as UTF-8 text.</summary>
    [OverloadResolutionPriority(-1)]
    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten)
    {
        return TryFormat(utf8Destination, out bytesWritten, default, null);
    }

    /// <inheritdoc/>
    public bool TryFormat(
        Span<byte> utf8Destination,
        out int bytesWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        return _value.TryFormat(utf8Destination, out bytesWritten, format, provider);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return _value.ToString();
    }

    /// <summary>
    /// Returns a string representation of this <see cref="SpeechSound"/> using the
    /// invariant culture.
    /// </summary>
    public string ToStringInvariant()
    {
        return _value.ToString();
    }

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        return _value.ToString();
    }

    /// <summary>Parses a character span using the default format provider.</summary>
    public static SpeechSound Parse(ReadOnlySpan<char> s)
    {
        return Parse(s, null);
    }

    /// <inheritdoc/>
    public static SpeechSound Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        return TryParse(s, provider, out var result)
            ? result
            : ThrowHelper.ThrowFormatException<SpeechSound>($"Could not parse {nameof(SpeechSound)}");
    }

    /// <summary>Attempts to parse a character span using the default format provider.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, out SpeechSound result)
    {
        return TryParse(s, null, out result);
    }

    /// <inheritdoc/>
    public static bool TryParse(
        ReadOnlySpan<char> s,
        IFormatProvider? provider,
        out SpeechSound result)
    {
        if (s.Length <= MaxCharCountToParse
            && SpeechSymbolSequence.TryParse(s, provider, out var symbols)
            && IsValidValue(symbols))
        {
            result = new(symbols, true);
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Parses the specified string into a <see cref="SpeechSound"/> using the
    /// invariant culture.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <exception cref="FormatException"><paramref name="s"/> is not in the correct format.</exception>
    public static SpeechSound ParseInvariant(string s)
    {
        return Parse(s, CultureInfo.InvariantCulture);
    }

    /// <summary>Parses a string using the default format provider.</summary>
    public static SpeechSound Parse(string s)
    {
        return Parse(s, null);
    }

    /// <inheritdoc/>
    public static SpeechSound Parse(string s, IFormatProvider? provider)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>Attempts to parse a string using the default format provider.</summary>
    public static bool TryParse([NotNullWhen(true)] string? s, out SpeechSound result)
    {
        return TryParse(s, null, out result);
    }

    /// <inheritdoc/>
    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        out SpeechSound result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Determines whether two <see cref="SpeechSound"/> values are equal.
    /// </summary>
    public static bool operator ==(SpeechSound left, SpeechSound right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two <see cref="SpeechSound"/> values are not equal.
    /// </summary>
    public static bool operator !=(SpeechSound left, SpeechSound right)
    {
        return !(left == right);
    }

    /// <summary>
    /// Determines if the specified sound is a consonant. Stress marks at its start are ignored.
    /// </summary>
    /// <remarks>
    /// The first symbol after the stress marks decides, so this method accepts more sounds than
    /// <see cref="Consonants"/> holds. The one exception is [ju], which is a vowel here, as in ⟨view⟩.
    /// </remarks>
    /// <returns><see langword="true"/> if the specified sound is a consonant, otherwise
    /// <see langword="false"/>.</returns>
    public static bool IsConsonant(SpeechSound sound)
    {
        var symbols = WithoutInitialStress(sound);

        return !symbols.IsEmpty
            && SpeechSymbol.StandsForConsonant(symbols[0])
            && !StartsWithYoo(symbols);
    }

    /// <summary>
    /// Determines if the specified sound is classified as a consonant. Stress marks at its start are ignored.
    /// </summary>
    /// <param name="sound">The sound, transcribed in the International Phonetic Alphabet.</param>
    /// <returns><see langword="true"/> if the specified sound is classified as a consonant, otherwise
    /// <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="sound"/> is <see langword="null"/></exception>
    /// <exception cref="ArgumentException"><paramref name="sound"/> is empty or contains only whitespace
    /// that does not form a valid sound. A word break is a valid sound and returns <see langword="false"/>.</exception>
    public static bool IsConsonant(string sound)
    {
        return TryParseForClassification(sound, out var result) && IsConsonant(result);
    }

    /// <summary>
    /// Determines if the specified sound is a vowel. Stress marks at its start are ignored.
    /// </summary>
    /// <remarks>
    /// The first symbol after the stress marks decides, so this method accepts more sounds than
    /// <see cref="Vowels"/> holds. [ju] is also a vowel here, as in ⟨view⟩.
    /// </remarks>
    /// <returns><see langword="true"/> if the specified sound is a vowel, otherwise
    /// <see langword="false"/>.</returns>
    public static bool IsVowel(SpeechSound sound)
    {
        var symbols = WithoutInitialStress(sound);

        return !symbols.IsEmpty
            && (SpeechSymbol.IsVowel(symbols[0]) || StartsWithYoo(symbols));
    }

    /// <summary>
    /// Determines if the specified sound is classified as a vowel. Stress marks at its start are ignored.
    /// </summary>
    /// <param name="sound">The sound, transcribed in the International Phonetic Alphabet.</param>
    /// <returns><see langword="true"/> if the specified sound is classified as a vowel, otherwise
    /// <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="sound"/> is <see langword="null"/></exception>
    /// <exception cref="ArgumentException"><paramref name="sound"/> is empty or contains only whitespace
    /// that does not form a valid sound. A word break is a valid sound and returns <see langword="false"/>.</exception>
    public static bool IsVowel(string sound)
    {
        return TryParseForClassification(sound, out var result) && IsVowel(result);
    }

    private static bool TryParseForClassification(string sound, out SpeechSound result)
    {
        // A space is a valid IPA word break. Only reject blank input if it cannot be parsed.
        if (TryParse(sound, CultureInfo.InvariantCulture, out result))
        {
            return true;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(sound);
        return false;
    }

    // [ju] is a consonant and a vowel, but English treats it as one vowel phoneme.
    private static bool StartsWithYoo(ReadOnlySpan<SpeechSymbol> symbols)
    {
        return symbols.Length > 1
            && symbols[0] == SpeechSymbol.VoicedPalatalApproximant
            && symbols[1] == SpeechSymbol.CloseBackRounded;
    }

    private static ReadOnlySpan<SpeechSymbol> WithoutInitialStress(SpeechSound sound)
    {
        var symbols = sound._value.AsSpan();
        var start = 0;

        while (start < symbols.Length
            && (symbols[start] == SpeechSymbol.PrimaryStress || symbols[start] == SpeechSymbol.SecondaryStress))
        {
            start++;
        }

        return symbols[start..];
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return _value.GetRepeatableHashCode();
    }

    /// <summary>
    /// Creates a sound from a single symbol, preserving the symbol's encoding.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is uninitialized.</exception>
    public static SpeechSound FromSymbol(SpeechSymbol value)
    {
        return new([value]);
    }

#pragma warning disable CA2225 // FromSymbol is the named alternative to this conversion.
    /// <summary>
    /// Converts a single symbol to a sound using <see cref="FromSymbol"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is uninitialized.</exception>
    public static explicit operator SpeechSound(SpeechSymbol value)
    {
        return FromSymbol(value);
    }

#pragma warning restore CA2225

#pragma warning disable CA2225 // A sound is already a sequence of symbols and conversion only exposes the stored sequence.
    /// <summary>
    /// Implicitly converts a <see cref="SpeechSound"/> to its underlying
    /// <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    public static implicit operator SpeechSymbolSequence(SpeechSound value)
    {
        return value._value;
    }

#pragma warning restore CA2225 // Operator overloads have named alternates

    /// <summary>
    /// The voiceless bilabial plosive, <c>⟨p⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_bilabial_plosive"/>.</remarks>
    public static readonly SpeechSound VoicelessBilabialPlosive =
        FromSymbol(SpeechSymbol.VoicelessBilabialPlosive);

    /// <summary>
    /// The voiced bilabial plosive, <c>⟨b⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_bilabial_plosive"/>.</remarks>
    public static readonly SpeechSound VoicedBilabialPlosive =
        FromSymbol(SpeechSymbol.VoicedBilabialPlosive);

    /// <summary>
    /// The voiced bilabial nasal, <c>⟨m⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_bilabial_nasal"/>.</remarks>
    public static readonly SpeechSound VoicedBilabialNasal =
        FromSymbol(SpeechSymbol.VoicedBilabialNasal);

    /// <summary>
    /// The voiced bilabial trill, <c>⟨ʙ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_bilabial_trill"/>.</remarks>
    public static readonly SpeechSound VoicedBilabialTrill =
        FromSymbol(SpeechSymbol.VoicedBilabialTrill);

    /// <summary>
    /// The voiceless bilabial fricative, <c>⟨ɸ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_bilabial_fricative"/>.</remarks>
    public static readonly SpeechSound VoicelessBilabialFricative =
        FromSymbol(SpeechSymbol.VoicelessBilabialFricative);

    /// <summary>
    /// The voiced bilabial fricative, <c>⟨β⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_bilabial_fricative"/>.</remarks>
    public static readonly SpeechSound VoicedBilabialFricative =
        FromSymbol(SpeechSymbol.VoicedBilabialFricative);

    /// <summary>
    /// The voiced labiodental nasal, <c>⟨ɱ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_labiodental_nasal"/>.</remarks>
    public static readonly SpeechSound VoicedLabiodentalNasal =
        FromSymbol(SpeechSymbol.VoicedLabiodentalNasal);

    /// <summary>
    /// The voiced labiodental flap, <c>⟨ⱱ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_labiodental_flap"/>.</remarks>
    public static readonly SpeechSound VoicedLabiodentalFlap =
        FromSymbol(SpeechSymbol.VoicedLabiodentalFlap);

    /// <summary>
    /// The voiceless labiodental fricative, <c>⟨f⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_labiodental_fricative"/>.</remarks>
    public static readonly SpeechSound VoicelessLabiodentalFricative =
        FromSymbol(SpeechSymbol.VoicelessLabiodentalFricative);

    /// <summary>
    /// The voiced labiodental fricative, <c>⟨v⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_labiodental_fricative"/>.</remarks>
    public static readonly SpeechSound VoicedLabiodentalFricative =
        FromSymbol(SpeechSymbol.VoicedLabiodentalFricative);

    /// <summary>
    /// The voiced labiodental approximant, <c>⟨ʋ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedLabiodentalApproximant =
        FromSymbol(SpeechSymbol.VoicedLabiodentalApproximant);

    /// <summary>
    /// The voiceless alveolar plosive, <c>⟨t⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessAlveolarPlosive =
        FromSymbol(SpeechSymbol.VoicelessAlveolarPlosive);

    /// <summary>
    /// The voiced alveolar plosive, <c>⟨d⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_dental_and_alveolar_plosives"/>.</remarks>
    public static readonly SpeechSound VoicedAlveolarPlosive =
        FromSymbol(SpeechSymbol.VoicedAlveolarPlosive);

    /// <summary>
    /// The voiced alveolar nasal, <c>⟨n⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_dental,_alveolar_and_postalveolar_nasals"/>.</remarks>
    public static readonly SpeechSound VoicedAlveolarNasal =
        FromSymbol(SpeechSymbol.VoicedAlveolarNasal);

    /// <summary>
    /// The voiced alveolar trill, <c>⟨r⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedAlveolarTrill =
        FromSymbol(SpeechSymbol.VoicedAlveolarTrill);

    /// <summary>
    /// The voiced alveolar tap or flap, <c>⟨ɾ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_dental_and_alveolar_taps_and_flaps"/>.</remarks>
    public static readonly SpeechSound VoicedAlveolarTap =
        FromSymbol(SpeechSymbol.VoicedAlveolarTap);

    /// <summary>
    /// The voiceless dental fricative, <c>⟨θ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_dental_fricative"/>.</remarks>
    public static readonly SpeechSound VoicelessDentalFricative =
        FromSymbol(SpeechSymbol.VoicelessDentalFricative);

    /// <summary>
    /// The voiced dental fricative, <c>⟨ð⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_dental_fricative"/>.</remarks>
    public static readonly SpeechSound VoicedDentalFricative =
        FromSymbol(SpeechSymbol.VoicedDentalFricative);

    /// <summary>
    /// The voiceless alveolar fricative, <c>⟨s⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_alveolar_fricative"/>.</remarks>
    public static readonly SpeechSound VoicelessAlveolarFricative =
        FromSymbol(SpeechSymbol.VoicelessAlveolarFricative);

    /// <summary>
    /// The voiced alveolar fricative, <c>⟨z⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_alveolar_fricative"/>.</remarks>
    public static readonly SpeechSound VoicedAlveolarFricative =
        FromSymbol(SpeechSymbol.VoicedAlveolarFricative);

    /// <summary>
    /// The voiceless postalveolar fricative, <c>⟨ʃ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_postalveolar_fricative"/>.</remarks>
    public static readonly SpeechSound VoicelessPostalveolarFricative =
        FromSymbol(SpeechSymbol.VoicelessPostalveolarFricative);

    /// <summary>
    /// The voiceless postalveolar affricate, <c>⟨t͡ʃ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessPostalveolarAffricate =
        new(
        [
            SpeechSymbol.VoicelessAlveolarPlosive,
            SpeechSymbol.TieBar,
            SpeechSymbol.VoicelessPostalveolarFricative
        ],
        true);

    /// <summary>
    /// The voiced postalveolar fricative, <c>⟨ʒ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_postalveolar_fricative"/>.</remarks>
    public static readonly SpeechSound VoicedPostalveolarFricative =
        FromSymbol(SpeechSymbol.VoicedPostalveolarFricative);

    /// <summary>
    /// The voiced postalveolar approximant, <c>⟨ɹ̠⟩</c>.
    /// </summary>
    /// <remarks>
    /// Most speakers of English pronounce ⟨r⟩ this way. Broad transcriptions often leave out the
    /// diacritic and write <see cref="VoicedAlveolarApproximant"/>.
    /// <para>See <see href="https://en.wikipedia.org/wiki/Voiced_alveolar_and_postalveolar_approximants"/>.</para>
    /// </remarks>
    public static readonly SpeechSound VoicedPostalveolarApproximant =
        new(
        [
            SpeechSymbol.VoicedAlveolarApproximant,
            SpeechSymbol.Retracted,
        ],
        true);

    /// <summary>
    /// The voiced postalveolar affricate, <c>⟨d͡ʒ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedPostalveolarAffricate = new(
        [
            SpeechSymbol.VoicedAlveolarPlosive,
            SpeechSymbol.TieBar,
            SpeechSymbol.VoicedPostalveolarFricative,
        ],
        true);

    /// <summary>
    /// The voiceless alveolar lateral fricative, <c>⟨ɬ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessAlveolarLateralFricative =
        FromSymbol(SpeechSymbol.VoicelessAlveolarLateralFricative);

    /// <summary>
    /// The voiced alveolar lateral fricative, <c>⟨ɮ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedAlveolarLateralFricative =
        FromSymbol(SpeechSymbol.VoicedAlveolarLateralFricative);

    /// <summary>
    /// The voiced alveolar approximant, <c>⟨ɹ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_alveolar_and_postalveolar_approximants"/>.</remarks>
    public static readonly SpeechSound VoicedAlveolarApproximant =
        FromSymbol(SpeechSymbol.VoicedAlveolarApproximant);

    /// <summary>
    /// The voiced alveolar lateral approximant, <c>⟨l⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_dental,_alveolar_and_postalveolar_lateral_approximants"/>.</remarks>
    public static readonly SpeechSound VoicedAlveolarLateralApproximant =
        FromSymbol(SpeechSymbol.VoicedAlveolarLateralApproximant);

    /// <summary>
    /// The voiceless retroflex plosive, <c>⟨ʈ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessRetroflexPlosive =
        FromSymbol(SpeechSymbol.VoicelessRetroflexPlosive);

    /// <summary>
    /// The voiced retroflex plosive, <c>⟨ɖ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedRetroflexPlosive =
        FromSymbol(SpeechSymbol.VoicedRetroflexPlosive);

    /// <summary>
    /// The voiced retroflex nasal, <c>⟨ɳ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedRetroflexNasal =
        FromSymbol(SpeechSymbol.VoicedRetroflexNasal);

    /// <summary>
    /// The voiced retroflex tap, <c>⟨ɽ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedRetroflexTap =
        FromSymbol(SpeechSymbol.VoicedRetroflexTap);

    /// <summary>
    /// The voiceless retroflex fricative, <c>⟨ʂ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessRetroflexFricative =
        FromSymbol(SpeechSymbol.VoicelessRetroflexFricative);

    /// <summary>
    /// The voiced retroflex fricative, <c>⟨ʐ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedRetroflexFricative =
        FromSymbol(SpeechSymbol.VoicedRetroflexFricative);

    /// <summary>
    /// The voiced retroflex approximant, <c>⟨ɻ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_retroflex_approximant"/>.</remarks>
    public static readonly SpeechSound VoicedRetroflexApproximant =
        FromSymbol(SpeechSymbol.VoicedRetroflexApproximant);

    /// <summary>
    /// The voiced retroflex lateral approximant, <c>⟨ɭ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedRetroflexLateralApproximant =
        FromSymbol(SpeechSymbol.VoicedRetroflexLateralApproximant);

    /// <summary>
    /// The voiceless palatal plosive, <c>⟨c⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessPalatalPlosive =
        FromSymbol(SpeechSymbol.VoicelessPalatalPlosive);

    /// <summary>
    /// The voiced palatal plosive, <c>⟨ɟ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedPalatalPlosive =
        FromSymbol(SpeechSymbol.VoicedPalatalPlosive);

    /// <summary>
    /// The voiced palatal nasal, <c>⟨ɲ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedPalatalNasal =
        FromSymbol(SpeechSymbol.VoicedPalatalNasal);

    /// <summary>
    /// The voiceless palatal fricative, <c>⟨ç⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessPalatalFricative =
        FromSymbol(SpeechSymbol.VoicelessPalatalFricative);

    /// <summary>
    /// The voiced palatal fricative, <c>⟨ʝ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedPalatalFricative =
        FromSymbol(SpeechSymbol.VoicedPalatalFricative);

    /// <summary>
    /// The voiced palatal approximant, or yod, <c>⟨j⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_palatal_approximant"/>.</remarks>
    public static readonly SpeechSound VoicedPalatalApproximant =
        FromSymbol(SpeechSymbol.VoicedPalatalApproximant);

    /// <summary>
    /// The voiced palatal lateral approximant, <c>⟨ʎ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedPalatalLateralApproximant =
        FromSymbol(SpeechSymbol.VoicedPalatalLateralApproximant);

    /// <summary>
    /// The voiceless velar plosive, <c>⟨k⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_velar_plosive"/>.</remarks>
    public static readonly SpeechSound VoicelessVelarPlosive =
        FromSymbol(SpeechSymbol.VoicelessVelarPlosive);

    /// <summary>
    /// The voiced velar plosive, <c>⟨ɡ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedVelarPlosive =
        FromSymbol(SpeechSymbol.VoicedVelarPlosive);

    /// <summary>
    /// The voiced velar nasal, <c>⟨ŋ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedVelarNasal =
        FromSymbol(SpeechSymbol.VoicedVelarNasal);

    /// <summary>
    /// The voiceless velar fricative, <c>⟨x⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_velar_fricative"/>.</remarks>
    public static readonly SpeechSound VoicelessVelarFricative =
        FromSymbol(SpeechSymbol.VoicelessVelarFricative);

    /// <summary>
    /// The voiced velar fricative, <c>⟨ɣ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedVelarFricative =
        FromSymbol(SpeechSymbol.VoicedVelarFricative);

    /// <summary>
    /// The voiced labial-velar approximant, <c>⟨w⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_labial%E2%80%93velar_approximant"/>.</remarks>
    public static readonly SpeechSound VoicedLabialVelarApproximant =
        FromSymbol(SpeechSymbol.VoicedLabialVelarApproximant);

    /// <summary>
    /// The voiceless labial-velar fricative, <c>⟨ʍ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_labial%E2%80%93velar_fricative"/>.</remarks>
    public static readonly SpeechSound VoicelessLabialVelarFricative =
        FromSymbol(SpeechSymbol.VoicelessLabialVelarFricative);

    /// <summary>
    /// The voiced velar approximant, <c>⟨ɰ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedVelarApproximant =
        FromSymbol(SpeechSymbol.VoicedVelarApproximant);

    /// <summary>
    /// The voiced velar lateral approximant, <c>⟨ʟ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedVelarLateralApproximant =
        FromSymbol(SpeechSymbol.VoicedVelarLateralApproximant);

    /// <summary>
    /// The voiceless uvular plosive, <c>⟨q⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessUvularPlosive =
        FromSymbol(SpeechSymbol.VoicelessUvularPlosive);

    /// <summary>
    /// The voiced uvular plosive, <c>⟨ɢ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedUvularPlosive =
        FromSymbol(SpeechSymbol.VoicedUvularPlosive);

    /// <summary>
    /// The voiced uvular nasal, <c>⟨ɴ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedUvularNasal =
        FromSymbol(SpeechSymbol.VoicedUvularNasal);

    /// <summary>
    /// The voiced uvular trill, <c>⟨ʀ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedUvularTrill =
        FromSymbol(SpeechSymbol.VoicedUvularTrill);

    /// <summary>
    /// The voiceless uvular fricative, <c>⟨χ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessUvularFricative =
        FromSymbol(SpeechSymbol.VoicelessUvularFricative);

    /// <summary>
    /// The voiced uvular fricative, <c>⟨ʁ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiced_uvular_fricative"/>.</remarks>
    public static readonly SpeechSound VoicedUvularFricative =
        FromSymbol(SpeechSymbol.VoicedUvularFricative);

    /// <summary>
    /// The voiceless pharyngeal fricative, <c>⟨ħ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessPharyngealFricative =
        FromSymbol(SpeechSymbol.VoicelessPharyngealFricative);

    /// <summary>
    /// The voiced pharyngeal fricative, <c>⟨ʕ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedPharyngealFricative =
        FromSymbol(SpeechSymbol.VoicedPharyngealFricative);

    /// <summary>
    /// The voiceless glottal plosive, or glottal stop, <c>⟨ʔ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicelessGlottalPlosive =
        FromSymbol(SpeechSymbol.VoicelessGlottalPlosive);

    /// <summary>
    /// The voiceless glottal fricative, <c>⟨h⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Voiceless_glottal_fricative"/>.</remarks>
    public static readonly SpeechSound VoicelessGlottalFricative =
        FromSymbol(SpeechSymbol.VoicelessGlottalFricative);

    /// <summary>
    /// The voiced glottal fricative, <c>⟨ɦ⟩</c>.
    /// </summary>
    public static readonly SpeechSound VoicedGlottalFricative =
        FromSymbol(SpeechSymbol.VoicedGlottalFricative);

    /// <summary>
    /// The close front unrounded vowel, <c>⟨i⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Close_front_unrounded_vowel"/>.</remarks>
    public static readonly SpeechSound CloseFrontUnroundedVowel =
        FromSymbol(SpeechSymbol.CloseFrontUnrounded);

    /// <summary>
    /// The close front rounded vowel, <c>⟨y⟩</c>.
    /// </summary>
    public static readonly SpeechSound CloseFrontRoundedVowel =
        FromSymbol(SpeechSymbol.CloseFrontRounded);

    /// <summary>
    /// The near-close near-front unrounded vowel, <c>⟨ɪ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Near-close_near-front_unrounded_vowel"/>.</remarks>
    public static readonly SpeechSound NearCloseNearFrontUnrounded =
        FromSymbol(SpeechSymbol.LaxCloseFrontUnrounded);

    /// <summary>
    /// The near-close near-front rounded vowel, <c>⟨ʏ⟩</c>.
    /// </summary>
    public static readonly SpeechSound NearCloseNearFrontRounded =
        FromSymbol(SpeechSymbol.LaxCloseFrontRounded);

    /// <summary>
    /// The close-mid front unrounded vowel, <c>⟨e⟩</c>.
    /// </summary>
    public static readonly SpeechSound CloseMidFrontUnroundedVowel =
        FromSymbol(SpeechSymbol.CloseMidFrontUnrounded);

    /// <summary>
    /// The close-mid front rounded vowel, <c>⟨ø⟩</c>.
    /// </summary>
    public static readonly SpeechSound CloseMidFrontRoundedVowel =
        FromSymbol(SpeechSymbol.CloseMidFrontRounded);

    /// <summary>
    /// The open-mid front unrounded vowel, <c>⟨ɛ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Open-mid_front_unrounded_vowel"/>.</remarks>
    public static readonly SpeechSound OpenMidFrontUnroundedVowel =
        FromSymbol(SpeechSymbol.OpenMidFrontUnrounded);

    /// <summary>
    /// The open-mid front rounded vowel, <c>⟨œ⟩</c>.
    /// </summary>
    public static readonly SpeechSound OpenMidFrontRoundedVowel =
        FromSymbol(SpeechSymbol.OpenMidFrontRounded);

    /// <summary>
    /// The near-open front unrounded vowel, <c>⟨æ⟩</c>.
    /// </summary>
    public static readonly SpeechSound NearOpenFrontUnroundedVowel =
        FromSymbol(SpeechSymbol.RaisedOpenFrontUnrounded);

    /// <summary>
    /// The open front unrounded vowel, <c>⟨a⟩</c>.
    /// </summary>
    public static readonly SpeechSound OpenFrontUnroundedVowel =
        FromSymbol(SpeechSymbol.OpenFrontUnrounded);

    /// <summary>
    /// The open front rounded vowel, <c>⟨ɶ⟩</c>.
    /// </summary>
    public static readonly SpeechSound OpenFrontRoundedVowel =
        FromSymbol(SpeechSymbol.OpenFrontRounded);

    /// <summary>
    /// The close central unrounded vowel, <c>⟨ɨ⟩</c>.
    /// </summary>
    public static readonly SpeechSound CloseCentralUnroundedVowel =
        FromSymbol(SpeechSymbol.CloseCentralUnrounded);

    /// <summary>
    /// The close central rounded vowel, <c>⟨ʉ⟩</c>.
    /// </summary>
    public static readonly SpeechSound CloseCentralRoundedVowel =
        FromSymbol(SpeechSymbol.CloseCentralRounded);

    /// <summary>
    /// The close-mid central unrounded vowel, <c>⟨ɘ⟩</c>.
    /// </summary>
    public static readonly SpeechSound CloseMidCentralUnroundedVowel =
        FromSymbol(SpeechSymbol.CloseMidCentralUnrounded);

    /// <summary>
    /// The close-mid central rounded vowel, <c>⟨ɵ⟩</c>.
    /// </summary>
    public static readonly SpeechSound CloseMidCentralRoundedVowel =
        FromSymbol(SpeechSymbol.CloseMidCentralRounded);

    /// <summary>
    /// The mid central vowel, or schwa, <c>⟨ə⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Mid_central_vowel"/>.</remarks>
    public static readonly SpeechSound MidCentralVowel =
        FromSymbol(SpeechSymbol.MidCentralSchwa);

    /// <summary>
    /// The open-mid central unrounded vowel, <c>⟨ɜ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Open-mid_central_unrounded_vowel"/>.</remarks>
    public static readonly SpeechSound OpenMidCentralUnroundedVowel =
        FromSymbol(SpeechSymbol.OpenMidCentralUnrounded);

    /// <summary>
    /// The open-mid central rounded vowel, <c>⟨ɞ⟩</c>.
    /// </summary>
    public static readonly SpeechSound OpenMidCentralRoundedVowel =
        FromSymbol(SpeechSymbol.OpenMidCentralRounded);

    /// <summary>
    /// The near-open central vowel, <c>⟨ɐ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Near-open_central_vowel"/>.</remarks>
    public static readonly SpeechSound NearOpenCentralUnroundedVowel =
        FromSymbol(SpeechSymbol.LoweredSchwa);

    /// <summary>
    /// The open central unrounded vowel, <c>⟨ä⟩</c>.
    /// </summary>
    public static readonly SpeechSound OpenCentralUnroundedVowel = new(
        [
            SpeechSymbol.OpenFrontUnrounded,
            SpeechSymbol.Centralized,
        ],
        true);

    /// <summary>
    /// The close back unrounded vowel, <c>⟨ɯ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Close_back_unrounded_vowel"/>.</remarks>
    public static readonly SpeechSound CloseBackUnroundedVowel =
        FromSymbol(SpeechSymbol.CloseBackUnrounded);

    /// <summary>
    /// The close back rounded vowel, <c>⟨u⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Close_back_rounded_vowel"/>.</remarks>
    public static readonly SpeechSound CloseBackRoundedVowel =
        FromSymbol(SpeechSymbol.CloseBackRounded);

    /// <summary>
    /// The near-close near-back rounded vowel, <c>⟨ʊ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Near-close_near-back_rounded_vowel"/>.</remarks>
    public static readonly SpeechSound NearCloseNearBackRoundedVowel =
        FromSymbol(SpeechSymbol.LaxCloseBackRounded);

    /// <summary>
    /// The close-mid back unrounded vowel, <c>⟨ɤ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Close-mid_back_unrounded_vowel"/>.</remarks>
    public static readonly SpeechSound CloseMidBackUnroundedVowel =
        FromSymbol(SpeechSymbol.CloseMidBackUnrounded);

    /// <summary>
    /// The close-mid back rounded vowel, <c>⟨o⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Close-mid_back_rounded_vowel"/>.</remarks>
    public static readonly SpeechSound CloseMidBackRoundedVowel =
        FromSymbol(SpeechSymbol.CloseMidBackRounded);

    /// <summary>
    /// The open-mid back unrounded vowel, <c>⟨ʌ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Open-mid_back_unrounded_vowel"/>.</remarks>
    public static readonly SpeechSound OpenMidBackUnroundedVowel =
        FromSymbol(SpeechSymbol.OpenMidBackUnrounded);

    /// <summary>
    /// The open-mid back rounded vowel, <c>⟨ɔ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Open-mid_back_rounded_vowel"/>.</remarks>
    public static readonly SpeechSound OpenMidBackRoundedVowel =
        FromSymbol(SpeechSymbol.OpenMidBackRounded);

    /// <summary>
    /// The open back unrounded vowel, <c>⟨ɑ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Open_back_unrounded_vowel"/>.</remarks>
    public static readonly SpeechSound OpenBackUnroundedVowel =
        FromSymbol(SpeechSymbol.OpenBackUnrounded);

    /// <summary>
    /// The open back rounded vowel, <c>⟨ɒ⟩</c>.
    /// </summary>
    /// <remarks>See <see href="https://en.wikipedia.org/wiki/Open_back_rounded_vowel"/>.</remarks>
    public static readonly SpeechSound OpenBackRoundedVowel =
        FromSymbol(SpeechSymbol.OpenBackRounded);

    /// <summary>
    /// The set of close (high) vowel sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> CloseVowels { get; } = FrozenSet.ToFrozenSet(
    [
        CloseFrontUnroundedVowel,
        CloseFrontRoundedVowel,
        CloseCentralUnroundedVowel,
        CloseCentralRoundedVowel,
        CloseBackUnroundedVowel,
        CloseBackRoundedVowel,
    ]);

    /// <summary>
    /// The set of near-close (near-high) vowel sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> NearCloseVowels { get; } = FrozenSet.ToFrozenSet(
    [
        NearCloseNearFrontUnrounded,
        NearCloseNearFrontRounded,
        NearCloseNearBackRoundedVowel,
    ]);

    /// <summary>
    /// The set of close-mid (high-mid) vowel sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> CloseMidVowels { get; } = FrozenSet.ToFrozenSet(
    [
        CloseMidFrontUnroundedVowel,
        CloseMidFrontRoundedVowel,
        CloseMidCentralUnroundedVowel,
        CloseMidCentralRoundedVowel,
        CloseMidBackUnroundedVowel,
        CloseMidBackRoundedVowel,
    ]);

    /// <summary>
    /// The set of mid vowel sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> MidVowels { get; } = FrozenSet.ToFrozenSet(
    [
        MidCentralVowel,
    ]);

    /// <summary>
    /// The set of open-mid (low-mid) vowel sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> OpenMidVowels { get; } = FrozenSet.ToFrozenSet(
    [
        OpenMidFrontUnroundedVowel,
        OpenMidFrontRoundedVowel,
        OpenMidCentralUnroundedVowel,
        OpenMidCentralRoundedVowel,
        OpenMidBackUnroundedVowel,
        OpenMidBackRoundedVowel,
    ]);

    /// <summary>
    /// The set of near-open (near-low) vowel sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> NearOpenVowels { get; } = FrozenSet.ToFrozenSet(
    [
        NearOpenFrontUnroundedVowel,
        NearOpenCentralUnroundedVowel,
    ]);

    /// <summary>
    /// The set of open (low) vowel sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> OpenVowels { get; } = FrozenSet.ToFrozenSet(
    [
        OpenFrontUnroundedVowel,
        OpenFrontRoundedVowel,
        OpenCentralUnroundedVowel,
        OpenBackUnroundedVowel,
        OpenBackRoundedVowel,
    ]);

    /// <summary>
    /// The set of the eight diphthongs of British English (Received Pronunciation). It does not hold [oʊ], which
    /// American English has in ⟨goat⟩.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Diphthongs { get; } = FrozenSet.ToFrozenSet(
    [
        ParseInvariant("aɪ"),
        ParseInvariant("aʊ"),
        ParseInvariant("ɔɪ"),
        ParseInvariant("eɪ"),
        ParseInvariant("əʊ"),
        ParseInvariant("ɪə"),
        ParseInvariant("eə"),
        ParseInvariant("ʊə"),
    ]);

    /// <summary>
    /// The set of vowel sounds that this type names, and the diphthongs in <see cref="Diphthongs"/>.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Vowels { get; } = FrozenSet.ToFrozenSet(
    [
        .. CloseVowels,
        .. NearCloseVowels,
        .. CloseMidVowels,
        .. MidVowels,
        .. OpenMidVowels,
        .. NearOpenVowels,
        .. OpenVowels,
        .. Diphthongs,
    ]);

    /// <summary>
    /// The set of bilabial consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Bilabials { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessBilabialPlosive,        // [p]
        VoicedBilabialPlosive,           // [b]
        VoicedBilabialNasal,             // [m]
        VoicedBilabialTrill,             // [ʙ]
        VoicelessBilabialFricative,      // [ɸ]
        VoicedBilabialFricative,         // [β]
    ]);

    /// <summary>
    /// The set of labiodental consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Labiodentals { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessLabiodentalFricative,   // [f]
        VoicedLabiodentalFricative,      // [v]
        VoicedLabiodentalNasal,          // [ɱ]
        VoicedLabiodentalFlap,           // [ⱱ]
        VoicedLabiodentalApproximant,    // [ʋ]
    ]);

    /// <summary>
    /// The set of dental consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Dentals { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessDentalFricative,        // [θ]
        VoicedDentalFricative,           // [ð]
    ]);

    /// <summary>
    /// The set of alveolar consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Alveolars { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessAlveolarPlosive,            // [t]
        VoicedAlveolarPlosive,               // [d]
        VoicedAlveolarNasal,                 // [n]
        VoicedAlveolarTrill,                 // [r]
        VoicelessAlveolarFricative,          // [s]
        VoicedAlveolarFricative,             // [z]
        VoicedAlveolarApproximant,           // [ɹ]
        VoicedAlveolarTap,                   // [ɾ]
        VoicelessAlveolarLateralFricative,   // [ɬ]
        VoicedAlveolarLateralFricative,      // [ɮ]
        VoicedAlveolarLateralApproximant,    // [l]
    ]);

    /// <summary>
    /// The set of postalveolar (and retroflex) consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> PostAlveolars { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessPostalveolarFricative,     // [ʃ]
        VoicelessPostalveolarAffricate,     // [t͡ʃ]
        VoicedPostalveolarFricative,        // [ʒ]
        VoicedPostalveolarAffricate,        // [d͡ʒ]
        VoicedPostalveolarApproximant,      // [ɹ̠]
        VoicelessRetroflexPlosive,          // [ʈ]
        VoicedRetroflexPlosive,             // [ɖ]
        VoicedRetroflexNasal,               // [ɳ]
        VoicedRetroflexApproximant,         // [ɻ]
        VoicedRetroflexTap,                 // [ɽ]
        VoicelessRetroflexFricative,        // [ʂ]
        VoicedRetroflexFricative,           // [ʐ]
        VoicedRetroflexLateralApproximant,  // [ɭ]
    ]);

    /// <summary>
    /// The set of palatal consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Palatals { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessPalatalPlosive,        // [c]
        VoicedPalatalPlosive,           // [ɟ]
        VoicedPalatalNasal,             // [ɲ]
        VoicelessPalatalFricative,      // [ç]
        VoicedPalatalFricative,         // [ʝ]
        VoicedPalatalApproximant,       // [j]
        VoicedPalatalLateralApproximant // [ʎ]
    ]);

    /// <summary>
    /// The set of velar consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Velars { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessVelarPlosive,      // [k]
        VoicedVelarPlosive,         // [ɡ]
        VoicedVelarNasal,           // [ŋ]
        VoicelessVelarFricative,    // [x]
        VoicedVelarFricative,       // [ɣ]
        VoicedVelarApproximant,     // [ɰ]
        VoicedVelarLateralApproximant, // [ʟ]
    ]);

    /// <summary>
    /// The set of uvular consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Uvulars { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessUvularPlosive,     // [q]
        VoicedUvularPlosive,        // [ɢ]
        VoicedUvularNasal,          // [ɴ]
        VoicelessUvularFricative,   // [χ]
        VoicedUvularFricative,      // [ʁ]
        VoicedUvularTrill,          // [ʀ]
    ]);

    /// <summary>
    /// The set of pharyngeal consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Pharyngeals { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessPharyngealFricative, // [ħ]
        VoicedPharyngealFricative,    // [ʕ]
    ]);

    /// <summary>
    /// The set of glottal consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Glottals { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessGlottalPlosive, // [ʔ]
        VoicelessGlottalFricative, // [h]
        VoicedGlottalFricative, // [ɦ]
    ]);

    /// <summary>
    /// The set of coarticulated consonant sounds.
    /// </summary>
    public static IReadOnlySet<SpeechSound> Coarticulated { get; } = FrozenSet.ToFrozenSet(
    [
        VoicelessLabialVelarFricative,       // [ʍ]
        VoicedLabialVelarApproximant,        // [w]
    ]);

    /// <summary>
    /// The set of consonant sounds that this type names (the union of <see cref="Bilabials"/>,
    /// <see cref="Labiodentals"/>, <see cref="Dentals"/>, <see cref="Alveolars"/>,
    /// <see cref="PostAlveolars"/>, <see cref="Palatals"/>, <see cref="Velars"/>,
    /// <see cref="Uvulars"/>, <see cref="Pharyngeals"/>, <see cref="Glottals"/>
    /// and <see cref="Coarticulated"/>).
    /// </summary>
    public static IReadOnlySet<SpeechSound> Consonants { get; } = FrozenSet.ToFrozenSet(
    [
        .. Bilabials,
        .. Labiodentals,
        .. Dentals,
        .. Alveolars,
        .. PostAlveolars,
        .. Palatals,
        .. Velars,
        .. Uvulars,
        .. Pharyngeals,
        .. Glottals,
        .. Coarticulated,
    ]);
}

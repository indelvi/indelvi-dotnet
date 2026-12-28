// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Hashing;
using Indelvi.Speech.Serialization;

namespace Indelvi.Speech;

/// <summary>
/// An immutable sequence of zero or more <see cref="SpeechSymbol"/> values. Compare it exactly
/// or ignore suprasegmental markers and diacritics with
/// <see cref="SpeechSymbolSequenceComparison.ConsonantsAndVowels"/>.
/// </summary>
[JsonConverter(typeof(JsonStringSpeechSymbolSequenceConverter))]
[StructLayout(LayoutKind.Sequential)]
[CollectionBuilder(typeof(SpeechSymbolSequence), "Create")]
public readonly struct SpeechSymbolSequence
    : IEquatable<SpeechSymbolSequence>,
      IEquatable<ReadOnlyMemory<SpeechSymbol>>,
      IEqualityOperators<SpeechSymbolSequence, SpeechSymbolSequence, bool>,
      ISpanFormattable,
      ISpanParsable<SpeechSymbolSequence>,
      ISpanFormattableCharCountProvider,
      IUtf8SpanFormattable,
      IRepeatableHash64
{
    private readonly ReadOnlyMemory<SpeechSymbol> _value;

    /// <summary>
    /// The maximum number of <see cref="SpeechSymbol"/> values in a <see cref="SpeechSymbolSequence"/> or a
    /// <see cref="SpeechTranscription"/> that is read from or written to JSON.
    /// </summary>
    /// <remarks>
    /// Reading or writing a longer value throws <see cref="System.Text.Json.JsonException"/>. The limit does not
    /// apply to values themselves, or to <see cref="Parse(string)"/> and <see cref="ToString()"/>.
    /// </remarks>
    public static int MaxJsonLength => 16_384;

    /// <summary>
    /// Initializes a new <see cref="SpeechSymbolSequence"/> by copying the symbols
    /// from <paramref name="value"/>.
    /// </summary>
    public SpeechSymbolSequence(IEnumerable<SpeechSymbol> value) : this(value.ToArray(), copy: false)
    {
    }

    /// <summary>
    /// Initializes a new <see cref="SpeechSymbolSequence"/> by copying the symbols
    /// from <paramref name="value"/>.
    /// </summary>
    public SpeechSymbolSequence(ReadOnlySpan<SpeechSymbol> value) : this(value.ToArray(), copy: false)
    {
    }

    /// <summary>
    /// Initializes a new <see cref="SpeechSymbolSequence"/> by copying the symbols
    /// from <paramref name="value"/>.
    /// </summary>
    public SpeechSymbolSequence(ReadOnlyMemory<SpeechSymbol> value) : this(value, true)
    {
    }

    private SpeechSymbolSequence(ReadOnlyMemory<SpeechSymbol> value, bool copy)
    {
        _value = copy ? value.ToArray() : value;
    }

    /// <summary>
    /// Creates a new <see cref="SpeechSymbolSequence"/> from the specified
    /// <paramref name="value"/>. Used as the collection builder.
    /// </summary>
    public static SpeechSymbolSequence Create(ReadOnlySpan<SpeechSymbol> value)
    {
        return new(value);
    }

    /// <summary>
    /// Returns a <see cref="SpeechSymbolSequence"/> that points to the same memory
    /// as <paramref name="value"/>. The caller is responsible for ensuring that the
    /// memory is not modified while the <see cref="SpeechSymbolSequence"/> is in use.
    /// </summary>
    public static SpeechSymbolSequence CreateUnsafe(ReadOnlyMemory<SpeechSymbol> value)
    {
        return new(value, copy: false);
    }

    /// <summary>
    /// Determines whether all of the characters in <paramref name="value"/> are valid
    /// strict-IPA characters. Returns <see langword="true"/> if the span is empty.
    /// </summary>
    public static bool IsValidValue(ReadOnlySpan<char> value)
    {
        return SpeechSymbol.AllStrictIpa(value);
    }

    /// <summary>
    /// Gets the <see cref="SpeechSymbol"/> at position <paramref name="i"/>.
    /// </summary>
    public SpeechSymbol this[int i] => _value.Span[i];

    /// <summary>
    /// Returns a sub-sequence starting at the specified <paramref name="start"/> index
    /// and containing <paramref name="length"/> symbols.
    /// </summary>
    public SpeechSymbolSequence Slice(int start, int length)
    {
        return new(_value.Slice(start, length), copy: false);
    }

    /// <summary>
    /// Gets a value indicating whether this sequence contains no symbols.
    /// </summary>
    public bool IsEmpty => _value.IsEmpty;

    /// <summary>
    /// Gets the number of <see cref="SpeechSymbol"/> values in this sequence.
    /// </summary>
    public int Length => _value.Length;

    /// <summary>
    /// Returns the underlying symbols as a <see cref="ReadOnlyMemory{T}"/>.
    /// </summary>
    public ReadOnlyMemory<SpeechSymbol> AsMemory()
    {
        return _value;
    }

    /// <summary>
    /// Returns the underlying symbols as a <see cref="ReadOnlySpan{T}"/>.
    /// </summary>
    public ReadOnlySpan<SpeechSymbol> AsSpan()
    {
        return _value.Span;
    }

    /// <summary>
    /// Returns the underlying symbols reinterpreted as a span of <see cref="char"/> values.
    /// </summary>
    public ReadOnlySpan<char> AsCharSpan()
    {
        return SpeechValuesMarshal.AsChars(_value.Span);
    }

    /// <summary>
    /// Returns the initial sound, or <see cref="SpeechSound.Empty"/> if there is no consonant or vowel.
    /// </summary>
    /// <remarks>
    /// Two vowels in a row are one sound, a diphthong. Consonants are separate sounds, except for the affricates
    /// <c>tʃ</c> and <c>dʒ</c>, and consonants that a tie bar joins, such as <c>t͡s</c> and <c>k͡p</c>. Diacritics,
    /// length, tones and the ejective mark, as in <c>kʼ</c>, stay with their sound. The result keeps the spelling
    /// of the sequence, so <c>dʒ</c> and <c>d͡ʒ</c> give different values. It leaves out a tie bar that joins the
    /// sound to nothing.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The initial sound has more than
    /// <see cref="SpeechSound.MaxLength"/> symbols.</exception>
    public SpeechSound GetInitialSound(bool includeInitialStressMarkers = false)
    {
        if (_value.IsEmpty)
        {
            return SpeechSound.Empty;
        }

        var span = _value.Span;

        // One more than the longest sound, for a tie bar that joins nothing and is left out at the end.
        Span<SpeechSymbol> buffer = stackalloc SpeechSymbol[SpeechSound.MaxLength + 1];
        SpeechSoundType? type = null;
        int? openTieBar = null; // where the buffer has a tie bar that has not joined a second letter yet
        var i = 0;
        var v = 0;

        foreach (var s in span)
        {
            if (type is null)
            {
                if (SpeechSymbol.StandsForConsonant(s))
                {
                    type = SpeechSoundType.Consonant;
                }
                else if (SpeechSymbol.IsVowel(s))
                {
                    type = SpeechSoundType.Vowel;
                    v++;
                }

                // Stress marks alone are not a sound. Once the buffer is full, only a letter can make it too long.
                if (type is not null
                    || (includeInitialStressMarkers && i < buffer.Length
                    && (s == SpeechSymbol.PrimaryStress || s == SpeechSymbol.SecondaryStress)))
                {
                    Append(buffer, ref i, s);
                }
            }
            // consonant or vowel followed by tie-bar
            else if (s == SpeechSymbol.TieBar || s == SpeechSymbol.TieBarBelow)
            {
                // a second tie bar in a row has no letter to join
                if (openTieBar is not null)
                {
                    break;
                }

                openTieBar = i;
                Append(buffer, ref i, s);
            }
            else if (type == SpeechSoundType.Consonant)
            {
                // do not join consonants, except with a tie bar or in tʃ and dʒ
                if (ModifiesPrecedingConsonantVowel(s) || s == SpeechSymbol.Ejective)
                {
                    Append(buffer, ref i, s);
                }
                else if ((s == 'ʃ' && buffer[i - 1] == 't')
                    || (s == 'ʒ' && buffer[i - 1] == 'd')
                    || (openTieBar is not null && SpeechSymbol.StandsForConsonant(s)))
                {
                    Append(buffer, ref i, s);
                    openTieBar = null;
                }
                else
                {
                    break;
                }
            }
            else if (type == SpeechSoundType.Vowel)
            {
                // Join vowel sounds for diphthongs.
                if (SpeechSymbol.IsVowel(s))
                {
                    if (v == 2)
                    {
                        break;
                    }

                    Append(buffer, ref i, s);
                    openTieBar = null;
                    v++;
                }
                else if (ModifiesPrecedingConsonantVowel(s))
                {
                    Append(buffer, ref i, s);
                }
                else
                {
                    break;
                }
            }
        }

        if (type is null)
        {
            return SpeechSound.Empty;
        }

        if (openTieBar is int position)
        {
            buffer[(position + 1)..i].CopyTo(buffer[position..]);
            i--;
        }

        if (i > SpeechSound.MaxLength)
        {
            ThrowTooLong();
        }

        return new(buffer[..i]);

        static void Append(Span<SpeechSymbol> buffer, ref int count, SpeechSymbol s)
        {
            if (count >= buffer.Length)
            {
                ThrowTooLong();
            }

            buffer[count] = s;
            count++;
        }

        static void ThrowTooLong()
        {
            ThrowHelper.ThrowInvalidOperationException("Initial speech sound is too long.");
        }

        static bool ModifiesPrecedingConsonantVowel(SpeechSymbol s)
        {
            // Every alternate symbol except the letter g is a combining mark.
            return SpeechSymbol.IsDiacritic(s)
                || (s != SpeechSymbol.VoicedVelarPlosiveAlt && SpeechSymbol.AlternativeIpa.Contains(s))
                || s == SpeechSymbol.Long
                || s == SpeechSymbol.HalfLong
                || s == SpeechSymbol.ExtraShort
                || s == SpeechSymbol.ExtraHighTone
                || s == SpeechSymbol.HighTone
                || s == SpeechSymbol.MidTone
                || s == SpeechSymbol.LowTone
                || s == SpeechSymbol.ExtraLowTone;
        }
    }

    /// <summary>
    /// Returns a value indicating whether this sequence is equal to <paramref name="other"/>.
    /// </summary>
    public bool Equals(ReadOnlySpan<SpeechSymbol> other)
    {
        return AsCharSpan().SequenceEqual(SpeechValuesMarshal.AsChars(other));
    }

    /// <inheritdoc/>
    public bool Equals(ReadOnlyMemory<SpeechSymbol> other)
    {
        return Equals(other.Span);
    }

    /// <inheritdoc/>
    public bool Equals(SpeechSymbolSequence other)
    {
        return Equals(other._value.Span);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is SpeechSymbolSequence other && Equals(other);
    }

    // RS0026 keeps a call from matching two overloads if a later release adds an optional parameter to one of them.
    // In each group below, the type of the required first parameter decides first.
#pragma warning disable RS0026 // Do not add multiple public overloads with optional parameters
    /// <summary>
    /// Returns a value indicating whether this sequence is equal to the characters of
    /// <paramref name="value"/>, using the specified <paramref name="comparison"/>.
    /// </summary>
    public bool Equals(
        [NotNullWhen(true)] string? value,
        SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.Exact)
    {
        return value is not null && Equals(value.AsSpan(), comparison);
    }

    /// <summary>
    /// Returns a value indicating whether this sequence is equal to the characters of
    /// <paramref name="chars"/>, using the specified <paramref name="comparison"/>.
    /// </summary>
    public bool Equals(
        CharSequence chars,
        SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.Exact)
    {
        return Equals(chars.Span, comparison);
    }

    /// <summary>
    /// Returns a value indicating whether this sequence is equal to the characters of
    /// <paramref name="chars"/>, using the specified <paramref name="comparison"/>.
    /// </summary>
    public bool Equals(
        ReadOnlySpan<char> chars,
        SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.Exact)
    {
        return comparison switch
        {
            SpeechSymbolSequenceComparison.Exact => AsCharSpan().SequenceEqual(chars),
            SpeechSymbolSequenceComparison.ConsonantsAndVowels =>
                StartsWithConsonantsAndVowels(AsCharSpan(), chars, out var rest) && SkipMarks(rest).IsEmpty,
            _ => ThrowHelper.ThrowArgumentOutOfRangeException<bool>(nameof(comparison)),
        };
    }

    /// <summary>
    /// Checks if the <paramref name="value"/> is contained within this <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    public bool Contains(SpeechSymbol value)
    {
        return AsCharSpan().Contains(value.Value);
    }

    /// <summary>
    /// Determines whether this sequence contains <paramref name="symbols"/> using the
    /// specified <paramref name="comparison"/>.
    /// </summary>
    public bool Contains(
        SpeechSymbolSequence symbols,
        SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.Exact)
    {
        return IndexOf(symbols, comparison) > -1;
    }

    /// <summary>
    /// Determines whether this sequence contains the characters of <paramref name="chars"/>
    /// using the specified <paramref name="comparison"/>.
    /// </summary>
    public bool Contains(
        ReadOnlySpan<char> chars,
        SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.Exact)
    {
        return IndexOf(chars, comparison) > -1;
    }

    /// <summary>
    /// Determines whether this sequence begins with the specified <paramref name="value"/>.
    /// </summary>
    public bool StartsWith(SpeechSymbol value)
    {
        return !IsEmpty && this[0] == value;
    }

    /// <summary>
    /// Determines whether this sequence begins with <paramref name="chars"/> using the
    /// specified <paramref name="comparison"/>.
    /// </summary>
    public bool StartsWith(
        SpeechSymbolSequence chars,
        SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.Exact)
    {
        return StartsWith(chars.AsCharSpan(), comparison);
    }

    /// <summary>
    /// Determines whether this sequence begins with the characters of <paramref name="chars"/>
    /// using the specified <paramref name="comparison"/>.
    /// </summary>
    public bool StartsWith(
        ReadOnlySpan<char> chars,
        SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.Exact)
    {
        return comparison switch
        {
            SpeechSymbolSequenceComparison.Exact => AsCharSpan().StartsWith(chars),
            SpeechSymbolSequenceComparison.ConsonantsAndVowels =>
                StartsWithConsonantsAndVowels(AsCharSpan(), chars, out _),
            _ => ThrowHelper.ThrowArgumentOutOfRangeException<bool>(nameof(comparison)),
        };
    }

    /// <summary>
    /// Returns the zero-based index of the first occurrence of <paramref name="symbols"/>
    /// in this sequence, or -1 if not found, using the specified <paramref name="comparison"/>.
    /// </summary>
    public int IndexOf(
        SpeechSymbolSequence symbols,
        SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.Exact)
    {
        return IndexOf(symbols.AsCharSpan(), comparison);
    }

    /// <summary>
    /// Returns the zero-based index of the first occurrence of <paramref name="chars"/>
    /// in this sequence, or -1 if not found, using the specified <paramref name="comparison"/>.
    /// </summary>
    public int IndexOf(
        ReadOnlySpan<char> chars,
        SpeechSymbolSequenceComparison comparison = SpeechSymbolSequenceComparison.Exact)
    {
        return comparison switch
        {
            SpeechSymbolSequenceComparison.Exact => AsCharSpan().IndexOf(chars),
            SpeechSymbolSequenceComparison.ConsonantsAndVowels => IndexOfConsonantsAndVowels(AsCharSpan(), chars),
            _ => ThrowHelper.ThrowArgumentOutOfRangeException<int>(nameof(comparison)),
        };

        static int IndexOfConsonantsAndVowels(ReadOnlySpan<char> value, ReadOnlySpan<char> chars)
        {
            chars = SkipMarks(chars);

            if (chars.IsEmpty)
            {
                return 0;
            }

            var start = value.IndexOf(chars[0]);

            if (start < 0)
            {
                return -1;
            }

            value = value[start..];

            if (StartsWithConsonantsAndVowels(value, chars, out var rest))
            {
                return start;
            }

            if (rest.IsEmpty)
            {
                // The value ended before chars did, so no later start has enough symbols.
                return -1;
            }

            // Copy both without their marks and let .NET search. To compare from each later start in turn, one symbol
            // at a time, takes much longer when the text repeats.
            const int MaxStackLength = 256;

            var length = value.Length + chars.Length;
            var rented = length > MaxStackLength ? ArrayPool<char>.Shared.Rent(length) : null;
            var buffer = rented ?? stackalloc char[MaxStackLength];

            var letters = CopyWithoutMarks(value, buffer);
            var index = letters.IndexOf(CopyWithoutMarks(chars, buffer[letters.Length..]));

            if (rented is not null)
            {
                // Do not leave the transcription or the search text in a shared buffer.
                ArrayPool<char>.Shared.Return(rented, clearArray: true);
            }

            return index < 0 ? -1 : start + GetPositionWithMarks(value, index);
        }

        static ReadOnlySpan<char> CopyWithoutMarks(ReadOnlySpan<char> chars, Span<char> destination)
        {
            var count = 0;

            foreach (var c in chars)
            {
                if (!SpeechSymbol.IsMark(c))
                {
                    destination[count++] = c;
                }
            }

            return destination[..count];
        }

        // Returns the position in chars of the character that has the given index when marks are left out.
        static int GetPositionWithMarks(ReadOnlySpan<char> chars, int index)
        {
            for (var position = 0; ; position++)
            {
                if (!SpeechSymbol.IsMark(chars[position]) && index-- == 0)
                {
                    return position;
                }
            }
        }
    }
#pragma warning restore RS0026

    // A comparison of consonants and vowels ignores marks, such as stress, length and diacritics, on both sides. It
    // cannot ignore a character that is not IPA, because text with one matches nothing. When the start matches,
    // rest is the text after it. When it does not, rest is empty only if the value ended first.
    private static bool StartsWithConsonantsAndVowels(
        ReadOnlySpan<char> value,
        ReadOnlySpan<char> start,
        out ReadOnlySpan<char> rest)
    {
        rest = value;

        foreach (var c in start)
        {
            if (SpeechSymbol.IsMark(c))
            {
                continue;
            }

            rest = SkipMarks(rest);

            if (rest.IsEmpty || rest[0] != c)
            {
                return false;
            }

            rest = rest[1..];
        }

        return true;
    }

    private static ReadOnlySpan<char> SkipMarks(ReadOnlySpan<char> chars)
    {
        var count = 0;

        while (count < chars.Length && SpeechSymbol.IsMark(chars[count]))
        {
            count++;
        }

        return chars[count..];
    }

    /// <inheritdoc/>
    public int GetCharCount(ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        return _value.Length;
    }

    /// <inheritdoc/>
    public int GetCharCount(string? format, IFormatProvider? formatProvider)
    {
        return _value.Length;
    }

    /// <summary>
    /// Returns an enumerator that iterates through the symbols in this sequence.
    /// </summary>
    public Enumerator GetEnumerator()
    {
        return new(_value.Span);
    }

#pragma warning disable CA1034 // Nested types should not be visible
    /// <summary>
    /// Enumerates the <see cref="SpeechSymbol"/> values of a <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    public ref struct Enumerator
#pragma warning restore CA1034 // Nested types should not be visible
    {
        private readonly ReadOnlySpan<SpeechSymbol> _span;
        private int _index;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Enumerator(ReadOnlySpan<SpeechSymbol> span)
        {
            _span = span;
            _index = -1;
        }

        /// <summary>
        /// Advances the enumerator to the next <see cref="SpeechSymbol"/>.
        /// </summary>
        /// <returns><see langword="true"/> if the enumerator advanced; <see langword="false"/>
        /// if the end of the sequence has been reached.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool MoveNext()
        {
            var index = _index + 1;

            if (index < _span.Length)
            {
                _index = index;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets the <see cref="SpeechSymbol"/> at the current position of the enumerator.
        /// </summary>
        public readonly SpeechSymbol Current
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _span[_index];
        }
    }

    /// <summary>
    /// Parses the specified character sequence into a <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    /// <remarks>
    /// A precomposed letter that is not a strict IPA symbol, such as <c>ĩ</c> (U+0129), is split into a letter
    /// and a combining mark. An application in invariant globalization mode cannot split it, so there the text
    /// is rejected.
    /// </remarks>
    public static SpeechSymbolSequence Parse(ReadOnlySpan<char> s)
    {
        return Parse(s, default);
    }

    /// <inheritdoc/>
    public static SpeechSymbolSequence Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        if (TryParse(s, provider, out var result))
        {
            return result;
        }

        // The text can be long or private, so leave it out of the message.
        ThrowHelper.ThrowFormatException($"Could not parse {nameof(SpeechSymbolSequence)}");
        return default; // unreachable
    }

    /// <summary>
    /// Parses the specified string into a <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    public static SpeechSymbolSequence Parse(string s)
    {
        return Parse(s, default);
    }

    /// <summary>
    /// Parses the specified string into a <see cref="SpeechSymbolSequence"/> using the
    /// invariant culture.
    /// </summary>
    public static SpeechSymbolSequence ParseInvariant(string s)
    {
        return Parse(s, CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public static SpeechSymbolSequence Parse(string s, IFormatProvider? provider)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse the specified character sequence into a <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    /// <remarks>
    /// A precomposed letter that is not a strict IPA symbol, such as <c>ĩ</c> (U+0129), is split into a letter
    /// and a combining mark. An application in invariant globalization mode cannot split it, so there the text
    /// is rejected.
    /// </remarks>
    public static bool TryParse(
        ReadOnlySpan<char> s,
        out SpeechSymbolSequence result)
    {
        return TryParse(s, default, out result);
    }

    /// <inheritdoc/>
    public static bool TryParse(
        ReadOnlySpan<char> s,
        IFormatProvider? provider,
        out SpeechSymbolSequence result)
    {
        if (TryParseExact(s, out result))
        {
            return true;
        }

        if (!CanNormalize(s))
        {
            return false;
        }

        // Some stored transcriptions use a precomposed character, such as U+0129 'ĩ', where strict IPA has a letter
        // and a combining mark (U+0069 'i' and U+0303). Try again with those characters split (NFD).

        var normalized = s.ToString().Normalize(NormalizationForm.FormD);

        return TryParseExact(ComposeCedillas(normalized), out result);

        // 'ç' (U+00E7) is the one strict-IPA symbol with a decomposition, so put it back together. The tilde
        // overlay (U+0334) is the only IPA mark that sorts before the cedilla (U+0327).
        static ReadOnlySpan<char> ComposeCedillas(string s)
        {
            if (!s.Contains('\u0327', StringComparison.Ordinal))
            {
                return s;
            }

            var chars = new char[s.Length];
            var length = 0;

            foreach (var c in s)
            {
                if (c == '\u0327')
                {
                    var letter = length - 1;

                    while (letter >= 0 && chars[letter] == '\u0334')
                    {
                        letter--;
                    }

                    if (letter < 0 || chars[letter] != 'c')
                    {
                        // No other letter takes a cedilla, so the text is not IPA.
                        return s;
                    }

                    chars[letter] = '\u00E7';
                    continue;
                }

                chars[length++] = c;
            }

            return chars.AsSpan(0, length);
        }

        static bool TryParseExact(ReadOnlySpan<char> s, out SpeechSymbolSequence result)
        {
            if (!IsValidValue(s))
            {
                result = default;
                return false;
            }

            result = new(SpeechValuesMarshal.AsSymbols(s));
            return true;
        }

        static bool CanNormalize(ReadOnlySpan<char> s)
        {
            // Normalizing sorts each run of combining marks, in time that grows with the square of the run's
            // length. 30 is the limit of Unicode's Stream-Safe Text Format (UAX #15), and no sound needs as many.
            const int maxCombiningMarks = 30;

            var marks = 0;

            foreach (var c in s)
            {
                // Normalization cannot turn an invalid ASCII character into a strict IPA symbol.
                if (char.IsAscii(c) && !SpeechSymbol.IsStrictIpaSymbol(c))
                {
                    return false;
                }

                // string.Normalize throws for a lone surrogate and, on some platforms, for a noncharacter such as
                // U+FFFE. No strict-IPA symbol needs a surrogate pair, so text with either is never IPA.
                if (char.IsSurrogate(c) || c is (>= '\uFDD0' and <= '\uFDEF') or '\uFFFE' or '\uFFFF')
                {
                    return false;
                }

                var isMark = char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark
                    or UnicodeCategory.SpacingCombiningMark
                    or UnicodeCategory.EnclosingMark;

                marks = isMark ? marks + 1 : 0;

                if (marks > maxCombiningMarks)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    /// Attempts to parse the specified string into a <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        out SpeechSymbolSequence result)
    {
        return TryParse(s, default, out result);
    }

    /// <inheritdoc/>
    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        out SpeechSymbolSequence result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return string.GetHashCode(AsCharSpan(), StringComparison.Ordinal);
    }

    /// <summary>
    /// Returns the zero-based index of the first occurrence of <paramref name="c"/>
    /// in this sequence, or -1 if it is not found.
    /// </summary>
    public int IndexOf(SpeechSymbol c)
    {
        return AsCharSpan().IndexOf(c.Value);
    }

    /// <summary>
    /// Returns the zero-based index of the last occurrence of <paramref name="c"/>
    /// in this sequence, or -1 if it is not found.
    /// </summary>
    public int LastIndexOf(SpeechSymbol c)
    {
        return AsCharSpan().LastIndexOf(c.Value);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return AsCharSpan().ToString();
    }

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        return ToString();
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
        var copied = AsCharSpan().TryCopyTo(destination);
        charsWritten = copied ? Length : 0;
        return copied;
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
        return Encoding.UTF8.TryGetBytes(AsCharSpan(), utf8Destination, out bytesWritten);
    }

    /// <summary>
    /// Determines whether two <see cref="SpeechSymbolSequence"/> values are equal.
    /// </summary>
    public static bool operator ==(SpeechSymbolSequence left, SpeechSymbolSequence right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Determines whether two <see cref="SpeechSymbolSequence"/> values are not equal.
    /// </summary>
    public static bool operator !=(SpeechSymbolSequence left, SpeechSymbolSequence right)
    {
        return !(left == right);
    }

#pragma warning disable CA2225 // Operator overloads have named alternates
    /// <summary>
    /// Concatenates two <see cref="SpeechSymbolSequence"/> values into a new sequence.
    /// </summary>
    public static SpeechSymbolSequence operator +(SpeechSymbolSequence left, SpeechSymbolSequence right)
#pragma warning restore CA2225 // Operator overloads have named alternates
    {
        var combined = new SpeechSymbol[left._value.Length + right._value.Length];
        left._value.Span.CopyTo(combined.AsSpan());
        right._value.Span.CopyTo(combined.AsSpan()[left._value.Length..]);
        return new(combined, copy: false);
    }

#pragma warning disable CA2225 // Operator overloads have named alternates (Parse)

    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="SpeechSymbolSequence"/> by parsing it.
    /// </summary>
    public static explicit operator SpeechSymbolSequence(string value)
    {
        return Parse(value, null);
    }

    /// <summary>
    /// Converts a <see cref="Span{T}"/> of <see cref="SpeechSymbol"/> to a
    /// <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    public static implicit operator SpeechSymbolSequence(Span<SpeechSymbol> symbols)
    {
        return new(symbols);
    }

    /// <summary>
    /// Converts a <see cref="ReadOnlySpan{T}"/> of <see cref="SpeechSymbol"/> to a
    /// <see cref="SpeechSymbolSequence"/>.
    /// </summary>
    public static implicit operator SpeechSymbolSequence(ReadOnlySpan<SpeechSymbol> symbols)
    {
        return new(symbols);
    }

#pragma warning restore CA2225 // Operator overloads have named alternates

    /// <summary>
    /// Copies speech symbols that are consonants or vowels from <paramref name="source"/>
    /// to <paramref name="destination"/>.
    /// </summary>
    /// <param name="source">The speech symbols to filter.</param>
    /// <param name="destination">The buffer for the copied consonants and vowels. It may overlap
    /// <paramref name="source"/>.</param>
    /// <param name="charsWritten">The count of symbols written into <paramref name="destination"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is not long enough to
    /// copy all of the consonant or vowel symbols.</exception>
    public static void CopyConsonantsAndVowels(
        ReadOnlySpan<SpeechSymbol> source,
        Span<SpeechSymbol> destination,
        out int charsWritten)
    {
        source = CopyIfOverwritten(source, destination);
        charsWritten = CopyConsonantsAndVowels(source, SpeechValuesMarshal.AsChars(source), destination);
    }

    /// <summary>
    /// Copies characters that are strict-IPA consonants or vowels from <paramref name="source"/>
    /// to <paramref name="destination"/>.
    /// </summary>
    /// <param name="source">The transcription characters to filter.</param>
    /// <param name="destination">The buffer for the copied consonants and vowels. It may overlap
    /// <paramref name="source"/>.</param>
    /// <param name="charsWritten">The count of characters written into <paramref name="destination"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="destination"/> is not long enough to
    /// copy all of the consonant or vowel symbols.</exception>
    public static void CopyConsonantsAndVowels(
        ReadOnlySpan<char> source,
        Span<char> destination,
        out int charsWritten)
    {
        source = CopyIfOverwritten(source, destination);
        charsWritten = CopyConsonantsAndVowels(source, source, destination);
    }

    // The chars are the text of the source.
    private static int CopyConsonantsAndVowels<T>(
        ReadOnlySpan<T> source,
        ReadOnlySpan<char> chars,
        Span<T> destination)
    {
        var count = 0;

        for (var i = 0; i < source.Length; i++)
        {
            if (!SpeechSymbol.IsConsonantOrVowel(chars[i]))
            {
                continue;
            }

            if (count >= destination.Length)
            {
                ThrowHelper.ThrowArgumentException(
                    "Unable to copy consonants and vowels: destination buffer is too short.");
            }

            destination[count++] = source[i];
        }

        return count;
    }

    // A destination that starts inside the source would overwrite symbols before they are read. One that starts at
    // or before the source never does, because filtering only moves symbols toward the start.
    private static ReadOnlySpan<T> CopyIfOverwritten<T>(ReadOnlySpan<T> source, ReadOnlySpan<T> destination)
    {
        return source.Overlaps(destination, out var offset) && offset > 0 ? source.ToArray() : source;
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(AsCharSpan());
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Indelvi.Speech.Serialization;

namespace Indelvi.Speech;

/// <summary>
/// A unit of speech sound transcription using the International Phonetic Alphabet,
/// together with notation type.
/// </summary>
[JsonConverter(typeof(JsonStringSpeechTranscriptionConverter))]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct SpeechTranscription
    : IEquatable<SpeechTranscription>,
      ISpanFormattable,
      ISpanParsable<SpeechTranscription>,
      ISpanFormattableCharCountProvider
{
    private readonly SpeechSymbolSequence _transcription;
    private readonly TranscriptionNotation _notation;

    /// <summary>
    /// An empty <see cref="SpeechTranscription"/> with no symbols and no notation.
    /// </summary>
    public static readonly SpeechTranscription Empty;

    /// <summary>
    /// The left square bracket <c>[</c> character used to open a phonetic transcription.
    /// </summary>
    public const char LeftSquareBracket = '[';

    /// <summary>
    /// The right square bracket <c>]</c> character used to close a phonetic transcription.
    /// </summary>
    public const char RightSquareBracket = ']';

    /// <summary>
    /// The slash <c>/</c> character used to delimit a phonemic transcription.
    /// </summary>
    public const char Slash = '/';

    /// <summary>
    /// The left brace <c>{</c> character used to open a prosodic transcription.
    /// </summary>
    public const char LeftBrace = '{';

    /// <summary>
    /// The right brace <c>}</c> character used to close a prosodic transcription.
    /// </summary>
    public const char RightBrace = '}';

    /// <summary>
    /// The left parenthesis <c>(</c> character used to open an indistinguishable or
    /// silent articulation transcription.
    /// </summary>
    public const char LeftParenthesis = '(';

    /// <summary>
    /// The right parenthesis <c>)</c> character used to close an indistinguishable or
    /// silent articulation transcription.
    /// </summary>
    public const char RightParenthesis = ')';

    /// <summary>
    /// The left double parenthesis <c>⸨</c> character used to open an obscured speech
    /// or obscuring noise transcription.
    /// </summary>
    public const char LeftDoubleParenthesis = '⸨';

    /// <summary>
    /// The right double parenthesis <c>⸩</c> character used to close an obscured speech
    /// or obscuring noise transcription.
    /// </summary>
    public const char RightDoubleParenthesis = '⸩';

    /// <summary>
    /// Initializes a new <see cref="SpeechTranscription"/> from a single <see cref="SpeechSymbol"/>
    /// and the specified <paramref name="notation"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="notation"/> is not a defined value.</exception>
    public SpeechTranscription(SpeechSymbol transcription, TranscriptionNotation notation)
        : this([transcription], notation)
    {
    }

    /// <summary>
    /// Initializes a new <see cref="SpeechTranscription"/> from a <see cref="SpeechSymbolSequence"/>
    /// and the specified <paramref name="notation"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="notation"/> is not a defined value.</exception>
    public SpeechTranscription(SpeechSymbolSequence transcription, TranscriptionNotation notation)
    {
        if (!Enum.IsDefined(notation))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(notation));
        }

        _transcription = transcription;
        _notation = notation;
    }

    /// <summary>
    /// Gets the <see cref="TranscriptionNotation"/> used by this transcription.
    /// </summary>
    public TranscriptionNotation Notation => _notation;

    /// <summary>
    /// Gets the underlying <see cref="SpeechSymbolSequence"/> for this transcription.
    /// </summary>
    public SpeechSymbolSequence Symbols => _transcription;

    /// <inheritdoc/>
    public override string ToString()
    {
        return string.Create(
            CharCount,
            this,
            static (destination, value) => value.TryFormat(destination, out _, default, null));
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
        charsWritten = CharCount;

        if (destination.Length < charsWritten)
        {
            charsWritten = 0;
            return false;
        }

        if (_notation != TranscriptionNotation.Undefined)
        {
            (destination[0], destination[charsWritten - 1]) = GetDelimiters(_notation);
            destination = destination[1..];
        }

        _transcription.AsCharSpan().CopyTo(destination);
        return true;
    }

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        return ToString();
    }

    /// <summary>Parses a character span using the default format provider.</summary>
    public static SpeechTranscription Parse(ReadOnlySpan<char> s)
    {
        return Parse(s, null);
    }

    /// <inheritdoc/>
    public static SpeechTranscription Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        return TryParse(s, provider, out var result)
            ? result
            : ThrowHelper.ThrowFormatException<SpeechTranscription>($"Could not parse {nameof(SpeechTranscription)}");
    }

    /// <summary>Attempts to parse a character span using the default format provider.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, out SpeechTranscription result)
    {
        return TryParse(s, null, out result);
    }

    /// <inheritdoc/>
    public static bool TryParse(
        ReadOnlySpan<char> s,
        IFormatProvider? provider,
        out SpeechTranscription result)
    {
        s = s.Trim();

        if (TryGetNotation(s, out var notation))
        {
            s = s[1..^1];
        }

        if (SpeechSymbolSequence.TryParse(s, provider, out var transcription))
        {
            result = new(transcription, notation);
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>Parses a string using the default format provider.</summary>
    public static SpeechTranscription Parse(string s)
    {
        return Parse(s, null);
    }

    /// <inheritdoc/>
    public static SpeechTranscription Parse(string s, IFormatProvider? provider)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>Attempts to parse a string using the default format provider.</summary>
    public static bool TryParse([NotNullWhen(true)] string? s, out SpeechTranscription result)
    {
        return TryParse(s, null, out result);
    }

    /// <inheritdoc/>
    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        out SpeechTranscription result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <summary>
    /// Attempts to determine the <see cref="TranscriptionNotation"/> for the specified
    /// <paramref name="value"/> by inspecting its leading and trailing delimiter characters.
    /// </summary>
    /// <remarks>
    /// The delimiters must be the first and last characters. This method does not ignore whitespace around them, as
    /// parsing does, and does not check the characters between them.
    /// </remarks>
    /// <param name="value">The candidate transcription characters.</param>
    /// <param name="notation">When this method returns <see langword="true"/>, contains the
    /// detected notation; otherwise <see cref="TranscriptionNotation.Undefined"/>.</param>
    /// <returns><see langword="true"/> if a known delimiter pair was matched; otherwise
    /// <see langword="false"/>.</returns>
    public static bool TryGetNotation(ReadOnlySpan<char> value, out TranscriptionNotation notation)
    {
        notation = value is [var first, .., var last]
            ? (first, last) switch
            {
                (LeftSquareBracket, RightSquareBracket) => TranscriptionNotation.Phonetic,
                (Slash, Slash) => TranscriptionNotation.Phonemic,
                (LeftBrace, RightBrace) => TranscriptionNotation.Prosodic,
                (LeftParenthesis, RightParenthesis) => TranscriptionNotation.IndistinguishableOrSilentArticulation,
                (LeftDoubleParenthesis, RightDoubleParenthesis) => TranscriptionNotation.ObscuredSpeechOrObscuringNoise,
                _ => TranscriptionNotation.Undefined,
            }
            : TranscriptionNotation.Undefined;

        return notation != TranscriptionNotation.Undefined;
    }

    // The reverse of TryGetNotation.
    private static (char Left, char Right) GetDelimiters(TranscriptionNotation notation)
    {
        return notation switch
        {
            TranscriptionNotation.Phonetic => (LeftSquareBracket, RightSquareBracket),
            TranscriptionNotation.Phonemic => (Slash, Slash),
            TranscriptionNotation.Prosodic => (LeftBrace, RightBrace),
            TranscriptionNotation.IndistinguishableOrSilentArticulation => (LeftParenthesis, RightParenthesis),
            TranscriptionNotation.ObscuredSpeechOrObscuringNoise => (LeftDoubleParenthesis, RightDoubleParenthesis),
            TranscriptionNotation.Undefined or _ => throw new UnreachableException("The notation has no delimiters."),
        };
    }

    // The number of symbols, and the two delimiters when the notation has them.
    internal int CharCount => _notation == TranscriptionNotation.Undefined
        ? _transcription.Length
        : _transcription.Length + 2;

    int ISpanFormattableCharCountProvider.GetCharCount(ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        return CharCount;
    }

    int IFormattableCharCountProvider.GetCharCount(string? format, IFormatProvider? formatProvider)
    {
        return CharCount;
    }
}

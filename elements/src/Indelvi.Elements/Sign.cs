// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Indelvi.Elements.Serialization;

namespace Indelvi.Elements;

/// <summary>
/// A word and the way in which it is expressed: spoken, gestured, pictured or written.
/// </summary>
/// <remarks>
/// The text of a sign is its modality, a colon and its word, such as <c>spoken:ball</c>. The text of
/// <see cref="Empty"/> is empty.
/// </remarks>
[JsonConverter(typeof(JsonStringSignConverter))]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Sign
    : ISpanFormattable,
      ISpanParsable<Sign>
{
    /// <summary>
    /// The maximum number of characters used to serialize a <see cref="Sign"/>
    /// value (modality, separator, word).
    /// </summary>
    public static readonly int MaxSerializedCharLength
        = SignModality.MaxSerializedCharLength + 1 + WordText.MaxSerializedCharLength;

    /// <summary>
    /// A <see cref="Sign"/> with no modality and no word.
    /// </summary>
    public static readonly Sign Empty;

    /// <summary>
    /// Initializes a new <see cref="Sign"/> with the specified modality and word.
    /// </summary>
    /// <param name="modality">The modality of the sign.</param>
    /// <param name="word">The word that identifies the sign.</param>
    /// <exception cref="ArgumentException">Only one of <paramref name="modality"/> and <paramref name="word"/> is
    /// uninitialized.</exception>
    public Sign(SignModality modality, WordText word)
    {
        var hasModality = modality != default;
        var hasWord = word != default(WordText);

        if (hasModality != hasWord)
        {
            throw new ArgumentException("Both modality and word must be specified, or both must be default.");
        }

        Modality = modality;
        Word = word;
    }

    /// <summary>
    /// The modality of the sign.
    /// </summary>
    public SignModality Modality { get; }

    /// <summary>
    /// The <see cref="WordText"/> that identifies the sign.
    /// </summary>
    public WordText Word { get; }

    /// <summary>
    /// Parses a <see cref="Sign"/> from the given character span.
    /// </summary>
    /// <param name="s">The characters to parse.</param>
    /// <returns>The parsed <see cref="Sign"/>.</returns>
    /// <exception cref="FormatException">The input is not in the expected format.</exception>
    public static Sign Parse(ReadOnlySpan<char> s)
    {
        return Parse(s, null);
    }

    /// <inheritdoc cref="ISpanParsable{TSelf}.Parse(ReadOnlySpan{char}, IFormatProvider?)"/>
    public static Sign Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        if (!TryParse(s, provider, out var result))
        {
            ThrowHelper.ThrowFormatException("The input is not a sign.");
        }

        return result;
    }

    /// <summary>
    /// Parses a <see cref="Sign"/> from the given string.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <returns>The parsed <see cref="Sign"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">The input is not in the expected format.</exception>
    public static Sign Parse(string s)
    {
        return Parse(s, null);
    }

    /// <inheritdoc cref="IParsable{TSelf}.Parse(string, IFormatProvider?)"/>
    public static Sign Parse(string s, IFormatProvider? provider)
    {
        ArgumentNullException.ThrowIfNull(s);

        return Parse(s.AsSpan(), provider);
    }

    /// <summary>
    /// Attempts to parse a <see cref="Sign"/> from the given character span.
    /// </summary>
    /// <param name="s">The characters to parse.</param>
    /// <param name="result">When this method returns, contains the parsed
    /// <see cref="Sign"/> if successful; otherwise the default value.</param>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise <see langword="false"/>.</returns>
    public static bool TryParse(
        ReadOnlySpan<char> s,
        out Sign result)
    {
        return TryParse(s, null, out result);
    }

    /// <inheritdoc cref="ISpanParsable{TSelf}.TryParse(ReadOnlySpan{char}, IFormatProvider?, out TSelf)"/>
    public static bool TryParse(
        ReadOnlySpan<char> s,
        IFormatProvider? provider,
        out Sign result)
    {
        if (s.IsEmpty)
        {
            result = Empty;
            return true;
        }

        // Bound the search for the separator even when the input has none.
        if (s.Length > MaxSerializedCharLength)
        {
            result = default;
            return false;
        }

        var i = s.IndexOf(':');

        if (i > 0
            && SignModality.TryParse(s[..i], provider, out var modality)
            && WordText.TryParse(s[(i + 1)..], provider, out var word))
        {
            result = new(modality, word);
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Attempts to parse a <see cref="Sign"/> from the given string.
    /// </summary>
    /// <param name="s">The string to parse.</param>
    /// <param name="result">When this method returns, contains the parsed
    /// <see cref="Sign"/> if successful; otherwise the default value.</param>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise <see langword="false"/>.</returns>
    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        out Sign result)
    {
        return TryParse(s, null, out result);
    }

    /// <inheritdoc cref="IParsable{TSelf}.TryParse(string?, IFormatProvider?, out TSelf)"/>
    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        out Sign result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }

        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return ToString(null, null);
    }

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        Span<char> buffer = stackalloc char[MaxSerializedCharLength];

        return TryFormat(buffer, out var charsWritten, format, formatProvider)
            ? buffer[..charsWritten].ToString()
            : throw new UnreachableException("The buffer holds every sign.");
    }

    /// <summary>
    /// Attempts to format the value of this <see cref="Sign"/> into the
    /// provided character span.
    /// </summary>
    /// <param name="destination">The span to write the formatted characters to.</param>
    /// <param name="charsWritten">When this method returns, contains the number
    /// of characters written to <paramref name="destination"/>.</param>
    /// <returns><see langword="true"/> if the formatting was successful; otherwise <see langword="false"/>.</returns>
    public bool TryFormat(
        Span<char> destination,
        out int charsWritten)
    {
        return TryFormat(destination, out charsWritten, null, null);
    }

    /// <inheritdoc/>
    public bool TryFormat(
        Span<char> destination,
        out int charsWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        charsWritten = 0;

        if (this == Empty)
        {
            return true;
        }

        if (format is ['G' or 'g'])
        {
            format = default;
        }

        if (!Modality.TryFormat(destination, out var modalityLength, format, provider)
            || modalityLength == destination.Length
            || !Word.TryFormat(destination[(modalityLength + 1)..], out var wordLength, format, provider))
        {
            return false;
        }

        destination[modalityLength] = ':';
        charsWritten = modalityLength + 1 + wordLength;
        return true;
    }
}

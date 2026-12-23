// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using Axiotypic.Globalization;
using Indelvi.Observations;

namespace Indelvi.Language;

/// <summary>
/// The range that every language identifier shares: <see cref="WordId"/>, <see cref="WordMeaningId"/>,
/// <see cref="SentenceId"/>, <see cref="SentenceMeaningId"/>, <see cref="ChecklistItemId"/> and
/// <see cref="TranscriptionId"/>.
/// </summary>
/// <remarks>
/// Identifiers of different types can have the same number, so store the type with the number. Each type converts to
/// a number, so C# also compares identifiers of different types, by their numbers.
/// </remarks>
public static class LanguageIds
{
    /// <summary>The smallest valid identifier value.</summary>
    public const ulong MinIdValue = 100000000001;

    /// <summary>The largest valid identifier value.</summary>
    public const ulong MaxIdValue = 999999999999;

    /// <summary><see cref="MaxIdValue"/> minus <see cref="MinIdValue"/>.</summary>
    public const ulong MaxRange = MaxIdValue - MinIdValue;

    internal static bool IsValidValue(ulong value)
    {
        return value is >= MinIdValue and <= MaxIdValue;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the text is empty or only white space, as
    /// <see cref="MemoryExtensions.IsWhiteSpace(ReadOnlySpan{char})"/> does for characters.
    /// </summary>
    internal static bool IsWhiteSpace(ReadOnlySpan<byte> utf8Text)
    {
        while (!utf8Text.IsEmpty)
        {
            _ = Rune.DecodeFromUtf8(utf8Text, out var rune, out var length);

            if (!Rune.IsWhiteSpace(rune))
            {
                return false;
            }

            utf8Text = utf8Text[length..];
        }

        return true;
    }

    /// <summary>
    /// Writes the language tag in the standard form of RFC 5646, such as <c>en-GB</c>, so that equal tags give the
    /// same bytes.
    /// </summary>
    /// <param name="language">The language tag.</param>
    /// <param name="destination">At least <see cref="LanguageTag.MaxSerializedByteLength"/> bytes.</param>
    /// <returns>The number of bytes written.</returns>
    internal static int WriteLanguage(LanguageTag language, Span<byte> destination)
    {
        _ = language.TryFormat(destination, out var written, "N", CultureInfo.InvariantCulture);
        return written;
    }

    /// <summary>
    /// Derives an identifier from the parts, joined in the order of the parameters with no separators.
    /// </summary>
    /// <param name="first">The bytes before the text.</param>
    /// <param name="text">The text, which is hashed as UTF-8.</param>
    /// <param name="second">The bytes after the text.</param>
    /// <param name="third">The bytes after <paramref name="second"/>.</param>
    internal static ulong GetHashedIdValue(
        ReadOnlySpan<byte> first,
        ReadOnlySpan<char> text,
        ReadOnlySpan<byte> second = default,
        ReadOnlySpan<byte> third = default)
    {
        return IdentifierValue.FromParts(MinIdValue, MaxIdValue, first, text, second, third);
    }

    /// <summary>
    /// Derives an identifier from the bytes.
    /// </summary>
    internal static ulong GetHashedIdValue(ReadOnlySpan<byte> bytes)
    {
        return IdentifierValue.FromBytes(MinIdValue, MaxIdValue, bytes);
    }

    /// <summary>
    /// Returns the value of an identifier that an observation takes as its parameter.
    /// </summary>
    /// <exception cref="ParameterTypeMismatchException">The identifier is uninitialized.</exception>
    /// <remarks>
    /// An uninitialized identifier cannot be written as JSON. This refuses one when an observation is created, before
    /// an application tries to store it.
    /// </remarks>
    internal static ulong GetParameterId(ulong value)
    {
        return value != 0
            ? value
            : throw new ParameterTypeMismatchException("An uninitialized identifier does not identify anything.");
    }

    internal static ulong GetRandomIdValue()
    {
        return IdentifierValue.GetRandom(MinIdValue, MaxIdValue);
    }
}

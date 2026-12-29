// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Globalization;
using Axiotypic.Hashing;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Elements;

/// <summary>
/// Identifies a word in one language with one meaning.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="FromWord(WordMeaningId, WordText, LanguageTag)"/> derives the identifier from the word, its meaning
/// and its language.
/// </para>
/// <para>
/// The calculation uses the standard form of the language tag. It treats <c>en-GB</c> and <c>en-gb</c> alike
/// and distinguishes both from <c>en</c>.
/// </para>
/// <para>
/// Two words can give the same identifier, so check that identifiers are unique when you add a word to a
/// collection. The word and the tag are joined with nothing between them, so "cats" in <c>en</c> and "cat" in
/// <c>sen</c> always do if they have the same meaning.
/// </para>
/// </remarks>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonUInt64ValueConverter<WordId>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct WordId
    : IEquatableValue<WordId, ulong>,
      IUtf8SpanSerializable<WordId>,
      IRepeatableHash64
{
    /// <summary>
    /// The maximum number of characters used to serialize a
    /// <see cref="WordId"/> value.
    /// </summary>
    public static int MaxSerializedCharLength => 16;

    /// <summary>Gets whether this value is initialized and can be serialized.</summary>
    public bool IsInitialized => _value != 0;

    /// <summary>Returns the value's text, or <c>&lt;uninitialized&gt;</c> for diagnostics if this is the default.</summary>
    public override string ToString()
    {
        return IsInitialized ? ToString(null, null) : "<uninitialized>";
    }

    /// <summary>
    /// The maximum number of bytes used to serialize a
    /// <see cref="WordId"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Initializes a new <see cref="WordId"/> from the given <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the valid range.</exception>
    public WordId(ulong value) : this(value, false)
    {
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the
    /// range of valid <see cref="WordId"/> values.
    /// </summary>
    public static bool IsValidValue(ulong value)
    {
        return LanguageIds.IsValidValue(value);
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the
    /// range of valid <see cref="WordId"/> values.
    /// </summary>
    public static bool IsValidValue(long value)
    {
        return IsValidValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Attempts to create a <see cref="WordId"/> from a <see cref="long"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <param name="id">When this method returns, contains the resulting
    /// <see cref="WordId"/> if the conversion succeeded; otherwise the default value.</param>
    /// <returns><see langword="true"/> if the value was within the valid range; otherwise <see langword="false"/>.</returns>
    public static bool TryFromInt64(long value, out WordId id)
    {
        return TryFromValue(unchecked((ulong)value), out id);
    }

    /// <summary>
    /// Creates a <see cref="WordId"/> from a <see cref="long"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the range of valid <see cref="WordId"/> values.</exception>
    public static WordId FromInt64(long value)
    {
        return FromValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Creates a <see cref="WordId"/> from a <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the range of valid <see cref="WordId"/> values.</exception>
    public static WordId FromUInt64(ulong value)
    {
        return FromValue(value);
    }

    /// <summary>Attempts to create a <see cref="WordId"/> from an unsigned integer.</summary>
    /// <param name="value">The identifier value.</param>
    /// <param name="id">The identifier on success, or its default value on failure.</param>
    /// <returns>Whether the value is within the valid identifier range.</returns>
    public static bool TryFromUInt64(ulong value, out WordId id)
    {
        return TryFromValue(value, out id);
    }

    /// <summary>
    /// Converts a <see cref="long"/> to a <see cref="WordId"/>.
    /// </summary>
    public static explicit operator WordId(long value)
    {
        return FromInt64(value);
    }

    /// <summary>
    /// Returns the <see cref="long"/> representation of this id, or zero for an uninitialized id.
    /// </summary>
    public long ToInt64()
    {
        return unchecked((long)_value);
    }

    /// <summary>
    /// Returns the <see cref="ulong"/> representation of this id, or zero for an uninitialized id.
    /// </summary>
    public ulong ToUInt64()
    {
        return _value;
    }

    /// <summary>
    /// Converts a <see cref="WordId"/> to a <see cref="long"/>, or an uninitialized id to zero.
    /// </summary>
    public static explicit operator long(WordId value)
    {
        return value.ToInt64();
    }

    /// <summary>
    /// Returns a random <see cref="WordId"/>.
    /// </summary>
    public static WordId GetRandomId()
    {
        return (WordId)LanguageIds.GetRandomIdValue();
    }

    /// <inheritdoc cref="FromWord(WordMeaningId, ReadOnlySpan{char}, LanguageTag)"/>
    public static WordId FromWord(WordMeaningId meaningId, WordText word, LanguageTag language)
    {
        return FromWord(meaningId, word.Span, language);
    }

    /// <summary>
    /// Gets an id for a word specified by the given meaning id, word characters and language.
    /// </summary>
    /// <param name="meaningId">The word meaning id.</param>
    /// <param name="word">The characters of the word.</param>
    /// <param name="language">The language of the word.</param>
    /// <returns>A <see cref="WordId"/> derived from the inputs.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="word"/> is empty or white space, or
    /// <paramref name="meaningId"/> or <paramref name="language"/> is uninitialized.</exception>
    public static WordId FromWord(WordMeaningId meaningId, ReadOnlySpan<char> word, LanguageTag language)
    {
        if (word.IsWhiteSpace())
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(word), "A word must be provided.");
        }

        return FromWordParts(meaningId, word, [], language);
    }

    /// <summary>
    /// Gets an id for a word specified by the given meaning id, UTF-8-encoded word bytes and language.
    /// </summary>
    /// <param name="meaningId">The word meaning id.</param>
    /// <param name="wordUtf8">The UTF-8 bytes of the word. The method hashes the bytes as supplied, without
    /// validating the encoding.</param>
    /// <param name="language">The language of the word.</param>
    /// <returns>A <see cref="WordId"/> derived from the inputs.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="wordUtf8"/> is empty or white space, or
    /// <paramref name="meaningId"/> or <paramref name="language"/> is uninitialized.</exception>
    public static WordId FromWord(WordMeaningId meaningId, ReadOnlySpan<byte> wordUtf8, LanguageTag language)
    {
        if (LanguageIds.IsWhiteSpace(wordUtf8))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(wordUtf8), "A word must be provided.");
        }

        return FromWordParts(meaningId, [], wordUtf8, language);
    }

    // The word is in one of the two forms and the other is empty. Both forms give the same bytes.
    private static WordId FromWordParts(
        WordMeaningId meaningId,
        ReadOnlySpan<char> word,
        ReadOnlySpan<byte> wordUtf8,
        LanguageTag language)
    {
        if (meaningId == default)
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(meaningId), "A meaning must be provided.");
        }

        if (language == default)
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(language), "A language must be provided.");
        }

        // Applications store these identifiers, so the hashed bytes must not change:
        // [meaning, 8 bytes little-endian][word, UTF-8][language in its standard form, ASCII].
        Span<byte> meaning = stackalloc byte[sizeof(ulong)];
        BinaryPrimitives.WriteUInt64LittleEndian(meaning, meaningId.ToUInt64());

        Span<byte> tag = stackalloc byte[LanguageTag.MaxSerializedByteLength];
        tag = tag[..LanguageIds.WriteLanguage(language, tag)];

        return new WordId(LanguageIds.GetHashedIdValue(meaning, word, wordUtf8, tag));
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

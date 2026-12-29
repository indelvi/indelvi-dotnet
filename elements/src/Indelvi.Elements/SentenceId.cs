// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Globalization;
using Axiotypic.Hashing;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Elements;

/// <summary>
/// Identifies a sentence in one language with one meaning.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="FromSentence"/> derives the identifier from the sentence, its meaning and its language.
/// </para>
/// <para>
/// The calculation uses the standard form of the language tag. It treats <c>en-GB</c> and <c>en-gb</c> alike
/// and distinguishes both from <c>en</c>.
/// </para>
/// <para>
/// Two sentences can give the same identifier, so check that identifiers are unique when you add a sentence to a
/// collection. The tag and the sentence are joined with nothing between them, so "a cat" in <c>en</c> and " cat" in
/// <c>ena</c> always do if they have the same meaning.
/// </para>
/// </remarks>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonUInt64ValueConverter<SentenceId>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct SentenceId
    : IEquatableValue<SentenceId, ulong>,
      IUtf8SpanSerializable<SentenceId>,
      IRepeatableHash64
{
    /// <summary>
    /// The maximum number of characters used to serialize a
    /// <see cref="SentenceId"/> value.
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
    /// <see cref="SentenceId"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Initializes a new <see cref="SentenceId"/> from the given <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the valid range.</exception>
    public SentenceId(ulong value) : this(value, false)
    {
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the
    /// range of valid <see cref="SentenceId"/> values.
    /// </summary>
    public static bool IsValidValue(ulong value)
    {
        return LanguageIds.IsValidValue(value);
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the
    /// range of valid <see cref="SentenceId"/> values.
    /// </summary>
    public static bool IsValidValue(long value)
    {
        return IsValidValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Attempts to create a <see cref="SentenceId"/> from a <see cref="long"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <param name="id">When this method returns, contains the resulting
    /// <see cref="SentenceId"/> if the conversion succeeded; otherwise the default value.</param>
    /// <returns><see langword="true"/> if the value was within the valid range; otherwise <see langword="false"/>.</returns>
    public static bool TryFromInt64(long value, out SentenceId id)
    {
        return TryFromValue(unchecked((ulong)value), out id);
    }

    /// <summary>
    /// Creates a <see cref="SentenceId"/> from a <see cref="long"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the range of valid <see cref="SentenceId"/> values.</exception>
    public static SentenceId FromInt64(long value)
    {
        return FromValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Creates a <see cref="SentenceId"/> from a <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the range of valid <see cref="SentenceId"/> values.</exception>
    public static SentenceId FromUInt64(ulong value)
    {
        return FromValue(value);
    }

    /// <summary>Attempts to create a <see cref="SentenceId"/> from an unsigned integer.</summary>
    /// <param name="value">The identifier value.</param>
    /// <param name="id">The identifier on success, or its default value on failure.</param>
    /// <returns>Whether the value is within the valid identifier range.</returns>
    public static bool TryFromUInt64(ulong value, out SentenceId id)
    {
        return TryFromValue(value, out id);
    }

    /// <summary>
    /// Converts a <see cref="long"/> to a <see cref="SentenceId"/>.
    /// </summary>
    public static explicit operator SentenceId(long value)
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
    /// Converts a <see cref="SentenceId"/> to a <see cref="long"/>, or an uninitialized id to zero.
    /// </summary>
    public static explicit operator long(SentenceId value)
    {
        return value.ToInt64();
    }

    /// <summary>
    /// Returns a random <see cref="SentenceId"/>.
    /// </summary>
    public static SentenceId GetRandomId()
    {
        return (SentenceId)LanguageIds.GetRandomIdValue();
    }

    /// <summary>
    /// Gets an id for a sentence specified by the given meaning id, language and characters.
    /// </summary>
    /// <param name="meaningId">The id of the meaning that the sentence expresses.</param>
    /// <param name="language">The language of the sentence.</param>
    /// <param name="sentence">The characters of the sentence.</param>
    /// <returns>A <see cref="SentenceId"/> derived from the inputs.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sentence"/> is empty or white space, or
    /// <paramref name="meaningId"/> or <paramref name="language"/> is uninitialized.</exception>
    public static SentenceId FromSentence(SentenceMeaningId meaningId, LanguageTag language, ReadOnlySpan<char> sentence)
    {
        if (sentence.IsWhiteSpace())
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(sentence), "A sentence must be provided.");
        }

        if (meaningId == default)
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(meaningId), "A meaning must be provided.");
        }

        if (language == default)
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(language), "A language must be provided.");
        }

        // Applications store these identifiers, so the hashed bytes must not change:
        // [meaning, decimal digits][language in its standard form, ASCII][sentence, UTF-8].
        Span<byte> prefix =
            stackalloc byte[SentenceMeaningId.MaxSerializedByteLength + LanguageTag.MaxSerializedByteLength];

        _ = meaningId.TryFormat(prefix, out var written, default, CultureInfo.InvariantCulture);
        written += LanguageIds.WriteLanguage(language, prefix[written..]);

        return new SentenceId(LanguageIds.GetHashedIdValue(prefix[..written], sentence));
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

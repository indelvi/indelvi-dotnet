// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Hashing;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Elements;

/// <summary>
/// Identifies one meaning of a word.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="FromWordMeaning(ReadOnlySpan{char}, AsciiString, AsciiString?)"/> derives the identifier from a
/// label and part-of-speech tags.
/// </para>
/// <para>
/// Two meanings can give the same identifier, so check that identifiers are unique when you add a meaning to a
/// collection. The label and the tags are joined with nothing between them, so the label "runVERB" with no tag and
/// the label "run" with the tag <c>VERB</c> always do.
/// </para>
/// </remarks>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonUInt64ValueConverter<WordMeaningId>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct WordMeaningId
    : IEquatableValue<WordMeaningId, ulong>,
      IUtf8SpanSerializable<WordMeaningId>,
      IRepeatableHash64
{
    /// <summary>
    /// The maximum number of characters used to serialize a
    /// <see cref="WordMeaningId"/> value.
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
    /// <see cref="WordMeaningId"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Initializes a new <see cref="WordMeaningId"/> from the given <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the valid range.</exception>
    public WordMeaningId(ulong value) : this(value, false)
    {
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the
    /// range of valid <see cref="WordMeaningId"/> values.
    /// </summary>
    public static bool IsValidValue(ulong value)
    {
        return LanguageIds.IsValidValue(value);
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the
    /// range of valid <see cref="WordMeaningId"/> values.
    /// </summary>
    public static bool IsValidValue(long value)
    {
        return IsValidValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Attempts to create a <see cref="WordMeaningId"/> from a <see cref="long"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <param name="id">When this method returns, contains the resulting
    /// <see cref="WordMeaningId"/> if the conversion succeeded; otherwise the default value.</param>
    /// <returns><see langword="true"/> if the value was within the valid range; otherwise <see langword="false"/>.</returns>
    public static bool TryFromInt64(long value, out WordMeaningId id)
    {
        return TryFromValue(unchecked((ulong)value), out id);
    }

    /// <summary>
    /// Creates a <see cref="WordMeaningId"/> from a <see cref="long"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the range of valid <see cref="WordMeaningId"/> values.</exception>
    public static WordMeaningId FromInt64(long value)
    {
        return FromValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Creates a <see cref="WordMeaningId"/> from a <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the range of valid <see cref="WordMeaningId"/> values.</exception>
    public static WordMeaningId FromUInt64(ulong value)
    {
        return FromValue(value);
    }

    /// <summary>Attempts to create a <see cref="WordMeaningId"/> from an unsigned integer.</summary>
    /// <param name="value">The identifier value.</param>
    /// <param name="id">The identifier on success, or its default value on failure.</param>
    /// <returns>Whether the value is within the valid identifier range.</returns>
    public static bool TryFromUInt64(ulong value, out WordMeaningId id)
    {
        return TryFromValue(value, out id);
    }

    /// <summary>
    /// Converts a <see cref="long"/> to a <see cref="WordMeaningId"/>.
    /// </summary>
    public static explicit operator WordMeaningId(long value)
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
    /// Converts a <see cref="WordMeaningId"/> to a <see cref="long"/>, or an uninitialized id to zero.
    /// </summary>
    public static explicit operator long(WordMeaningId value)
    {
        return value.ToInt64();
    }

    /// <summary>
    /// Returns a random <see cref="WordMeaningId"/>.
    /// </summary>
    public static WordMeaningId GetRandomId()
    {
        return (WordMeaningId)LanguageIds.GetRandomIdValue();
    }

    /// <summary>
    /// Derives a word meaning identifier from a label and universal part-of-speech tag without a treebank tag.
    /// </summary>
    /// <param name="label">The case-sensitive label of the meaning.</param>
    /// <param name="pos">The universal part-of-speech tag, such as <c>VERB</c>.</param>
    /// <returns>The same identifier as passing <see langword="null"/> for the treebank tag.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="label"/> is empty or white space.</exception>
    public static WordMeaningId FromWordMeaning(ReadOnlySpan<char> label, AsciiString pos)
    {
        return FromWordMeaning(label, pos, null);
    }

    /// <summary>
    /// Gets an id for a word meaning specified by the given label, universal POS tag and treebank POS tag.
    /// </summary>
    /// <param name="label">The case-sensitive label of the meaning.</param>
    /// <param name="pos">The universal part-of-speech tag, such as <c>VERB</c>. The method accepts any ASCII
    /// text and preserves its case.</param>
    /// <param name="altPos">The treebank part-of-speech tag, such as <c>VB</c>, or
    /// <see langword="null"/>.</param>
    /// <returns>A <see cref="WordMeaningId"/> derived from the inputs.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="label"/> is empty or white space.</exception>
    public static WordMeaningId FromWordMeaning(ReadOnlySpan<char> label, AsciiString pos, AsciiString? altPos)
    {
        if (label.IsWhiteSpace())
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(label), "A label must be provided.");
        }

        // Applications store these identifiers, so the hashed bytes must not change:
        // [label, UTF-8][part of speech, ASCII][treebank tag, ASCII].
        return new WordMeaningId(
            LanguageIds.GetHashedIdValue([], label, pos.AsBytes(), altPos.GetValueOrDefault().AsBytes()));
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

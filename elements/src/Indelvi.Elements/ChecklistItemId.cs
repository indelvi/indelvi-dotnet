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
/// Identifies an item of a vocabulary checklist.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="FromReference(Identifier)"/> derives the identifier from the item's public reference, so a program
/// that has the reference needs no lookup.
/// </para>
/// <para>
/// Keep an item's reference when its words or meanings are reorganized, because recorded observations hold the
/// identifier. If the question itself changes, add a new item with its own reference.
/// </para>
/// <para>
/// Two references can give the same identifier. Check that identifiers are unique when you publish a checklist.
/// </para>
/// </remarks>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonUInt64ValueConverter<ChecklistItemId>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct ChecklistItemId
    : IEquatableValue<ChecklistItemId, ulong>,
      IUtf8SpanSerializable<ChecklistItemId>,
      IRepeatableHash64
{
    /// <summary>
    /// The maximum number of characters used to serialize a
    /// <see cref="ChecklistItemId"/> value.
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
    /// <see cref="ChecklistItemId"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Initializes a new <see cref="ChecklistItemId"/> from the given <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the valid range.</exception>
    public ChecklistItemId(ulong value) : this(value, false)
    {
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the
    /// range of valid <see cref="ChecklistItemId"/> values.
    /// </summary>
    public static bool IsValidValue(ulong value)
    {
        return LanguageIds.IsValidValue(value);
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the
    /// range of valid <see cref="ChecklistItemId"/> values.
    /// </summary>
    public static bool IsValidValue(long value)
    {
        return IsValidValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Attempts to create a <see cref="ChecklistItemId"/> from a <see cref="long"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <param name="id">When this method returns, contains the resulting
    /// <see cref="ChecklistItemId"/> if the conversion succeeded; otherwise the default value.</param>
    /// <returns><see langword="true"/> if the value was within the valid range; otherwise <see langword="false"/>.</returns>
    public static bool TryFromInt64(long value, out ChecklistItemId id)
    {
        return TryFromValue(unchecked((ulong)value), out id);
    }

    /// <summary>
    /// Creates a <see cref="ChecklistItemId"/> from a <see cref="long"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the range of valid <see cref="ChecklistItemId"/> values.</exception>
    public static ChecklistItemId FromInt64(long value)
    {
        return FromValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Creates a <see cref="ChecklistItemId"/> from a <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the range of valid <see cref="ChecklistItemId"/> values.</exception>
    public static ChecklistItemId FromUInt64(ulong value)
    {
        return FromValue(value);
    }

    /// <summary>Attempts to create a <see cref="ChecklistItemId"/> from an unsigned integer.</summary>
    /// <param name="value">The identifier value.</param>
    /// <param name="id">The identifier on success, or its default value on failure.</param>
    /// <returns>Whether the value is within the valid identifier range.</returns>
    public static bool TryFromUInt64(ulong value, out ChecklistItemId id)
    {
        return TryFromValue(value, out id);
    }

    /// <summary>
    /// Converts a <see cref="long"/> to a <see cref="ChecklistItemId"/>.
    /// </summary>
    public static explicit operator ChecklistItemId(long value)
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
    /// Converts a <see cref="ChecklistItemId"/> to a <see cref="long"/>, or an uninitialized id to zero.
    /// </summary>
    public static explicit operator long(ChecklistItemId value)
    {
        return value.ToInt64();
    }

    /// <summary>
    /// Returns a random <see cref="ChecklistItemId"/>.
    /// </summary>
    public static ChecklistItemId GetRandomId()
    {
        return (ChecklistItemId)LanguageIds.GetRandomIdValue();
    }

    /// <summary>
    /// Derives the id of the checklist item with the given public reference.
    /// </summary>
    /// <param name="reference">The item's public reference.</param>
    /// <returns>A <see cref="ChecklistItemId"/> derived from the reference.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="reference"/> is uninitialized.</exception>
    public static ChecklistItemId FromReference(Identifier reference)
    {
        if (reference == default)
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(reference), "A reference must be provided.");
        }

        // An Identifier is ASCII, so its bytes are already its UTF-8 encoding and match what the
        // char overload produces for the same reference.
        return FromReferenceUtf8(reference.AsBytes());
    }

    /// <summary>
    /// Derives the id of the checklist item with the given public reference.
    /// </summary>
    /// <param name="reference">The characters of the item's public reference.</param>
    /// <returns>A <see cref="ChecklistItemId"/> derived from the reference.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="reference"/> is empty or
    /// white space.</exception>
    public static ChecklistItemId FromReference(ReadOnlySpan<char> reference)
    {
        if (reference.IsWhiteSpace())
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(reference), "A reference must be provided.");
        }

        // Applications store these identifiers, so the hashed bytes must not change: [reference, UTF-8].
        return new ChecklistItemId(LanguageIds.GetHashedIdValue([], reference));
    }

    /// <summary>
    /// Derives the id of the checklist item with the given UTF-8-encoded public reference.
    /// </summary>
    /// <param name="referenceUtf8">The UTF-8 bytes of the item's public reference. The method hashes the bytes
    /// as supplied, without validating the encoding.</param>
    /// <returns>A <see cref="ChecklistItemId"/> derived from the reference.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="referenceUtf8"/> is empty or
    /// white space.</exception>
    public static ChecklistItemId FromReferenceUtf8(ReadOnlySpan<byte> referenceUtf8)
    {
        if (LanguageIds.IsWhiteSpace(referenceUtf8))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(referenceUtf8), "A reference must be provided.");
        }

        return new ChecklistItemId(LanguageIds.GetHashedIdValue(referenceUtf8));
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

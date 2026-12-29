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
/// Identifies a transcription by a number that the application chooses.
/// </summary>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonUInt64ValueConverter<TranscriptionId>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct TranscriptionId
    : IEquatableValue<TranscriptionId, ulong>,
      IUtf8SpanSerializable<TranscriptionId>,
      IRepeatableHash64
{
    /// <summary>
    /// The maximum number of characters used to serialize a <see cref="TranscriptionId"/> value.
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
    /// The maximum number of bytes used to serialize a <see cref="TranscriptionId"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Initializes a new <see cref="TranscriptionId"/> from the given <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is
    /// outside the valid range.</exception>
    public TranscriptionId(ulong value) : this(value, false)
    {
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the valid id range.
    /// </summary>
    public static bool IsValidValue(ulong value)
    {
        return LanguageIds.IsValidValue(value);
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the valid id range.
    /// </summary>
    public static bool IsValidValue(long value)
    {
        return IsValidValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Attempts to create a <see cref="TranscriptionId"/> from a <see cref="long"/>.
    /// </summary>
    public static bool TryFromInt64(long value, out TranscriptionId id)
    {
        return TryFromValue(unchecked((ulong)value), out id);
    }

    /// <summary>
    /// Creates a <see cref="TranscriptionId"/> from a <see cref="long"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is outside the valid id range.</exception>
    public static TranscriptionId FromInt64(long value)
    {
        return FromValue(unchecked((ulong)value));
    }

    /// <summary>
    /// Creates a <see cref="TranscriptionId"/> from a <see cref="ulong"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is outside the valid id range.</exception>
    public static TranscriptionId FromUInt64(ulong value)
    {
        return FromValue(value);
    }

    /// <summary>Attempts to create a <see cref="TranscriptionId"/> from an unsigned integer.</summary>
    /// <param name="value">The identifier value.</param>
    /// <param name="id">The identifier on success, or its default value on failure.</param>
    /// <returns>Whether the value is within the valid identifier range.</returns>
    public static bool TryFromUInt64(ulong value, out TranscriptionId id)
    {
        return TryFromValue(value, out id);
    }

    /// <summary>
    /// Converts a <see cref="long"/> to a <see cref="TranscriptionId"/>.
    /// </summary>
    public static explicit operator TranscriptionId(long value)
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
    /// Converts a <see cref="TranscriptionId"/> to a <see cref="long"/>, or an uninitialized id to zero.
    /// </summary>
    public static explicit operator long(TranscriptionId value)
    {
        return value.ToInt64();
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

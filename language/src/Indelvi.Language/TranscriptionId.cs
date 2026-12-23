// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic.Values;
using Axiotypic.Values.Primitives;
using Axiotypic.Values.Primitives.Hashing;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Language;

/// <summary>
/// A value used to identify a transcription.
/// </summary>
[EquatableValue(RejectDefault = true)]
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

    /// <summary>
    /// The maximum number of bytes used to serialize a <see cref="TranscriptionId"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Initializes a new <see cref="TranscriptionId"/> from the given <see cref="ulong"/>.
    /// </summary>
    /// <param name="value">The id value.</param>
    public TranscriptionId(ulong value) : this(value, false)
    {
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the valid id range.
    /// </summary>
    public static bool IsValidValue(ulong value)
    {
        return value is <= LanguageIds.MaxIdValue and >= LanguageIds.MinIdValue;
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is within the valid id range.
    /// </summary>
    public static bool IsValidValue(long value)
    {
        return value is <= ((long)LanguageIds.MaxIdValue) and >= ((long)LanguageIds.MinIdValue);
    }

    /// <summary>
    /// Attempts to create a <see cref="TranscriptionId"/> from a <see cref="long"/>.
    /// </summary>
    public static bool TryFromInt64(long value, out TranscriptionId id)
    {
        if (IsValidValue(value))
        {
            id = new TranscriptionId((ulong)value);
            return true;
        }

        id = default;
        return false;
    }

    /// <summary>
    /// Creates a <see cref="TranscriptionId"/> from a <see cref="long"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is outside the valid id range.</exception>
    public static TranscriptionId FromInt64(long value)
    {
        if (!IsValidValue(value))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(value));
        }

        return new TranscriptionId((ulong)value);
    }

    /// <summary>
    /// Creates a <see cref="TranscriptionId"/> from a <see cref="ulong"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is outside the valid id range.</exception>
    public static TranscriptionId FromUInt64(ulong value)
    {
        if (!IsValidValue(value))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(value));
        }

        return new TranscriptionId(value);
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
        unchecked
        {
            return (long)_value;
        }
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
    public static implicit operator long(TranscriptionId value)
    {
        return value.ToInt64();
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

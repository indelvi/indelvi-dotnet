// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic.Values;
using Axiotypic.Values.Primitives;
using Axiotypic.Values.Primitives.Hashing;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// A value used to identify a Measure.
/// </summary>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonUInt64ValueConverter<MeasureId>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct MeasureId
    : IEquatableValue<MeasureId, ulong>,
      IUtf8SpanSerializable<MeasureId>,
      IRepeatableHash64
{
    /// <summary>
    /// The minimum value of a <see cref="MeasureId"/>.
    /// </summary>
    public const ulong MinIdValue = 100000000001;

    /// <summary>
    /// The maximum value of a <see cref="MeasureId"/>.
    /// </summary>
    public const ulong MaxIdValue = 999999999999;

    /// <summary>
    /// Gets the maximum length, in characters, of the serialized representation of a <see cref="MeasureId"/>.
    /// </summary>
    public static int MaxSerializedCharLength => 16;

    /// <summary>
    /// Gets the maximum length, in bytes, of the serialized representation of a <see cref="MeasureId"/>.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Initializes a new <see cref="MeasureId"/> from the specified value.
    /// </summary>
    /// <param name="value">The underlying identifier value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is less than
    /// <see cref="MinIdValue"/> or greater than <see cref="MaxIdValue"/>.</exception>
    public MeasureId(ulong value) : this(value, false)
    {
    }

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="MeasureId"/> value.
    /// </summary>
    public static bool IsValidValue(ulong value)
    {
        return value is <= MaxIdValue and >= MinIdValue;
    }

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="MeasureId"/> value.
    /// </summary>
    public static bool IsValidValue(long value)
    {
        return value is <= ((long)MaxIdValue) and >= ((long)MinIdValue);
    }

    /// <summary>
    /// Attempts to create a <see cref="MeasureId"/> from the specified <see cref="long"/> value.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    /// <param name="id">When this method returns, contains the resulting <see cref="MeasureId"/>
    /// if conversion succeeded, or the default value otherwise.</param>
    /// <returns><see langword="true"/> if conversion succeeded; otherwise, <see langword="false"/>.</returns>
    public static bool TryFromInt64(long value, out MeasureId id)
    {
        if (IsValidValue(value))
        {
            id = new MeasureId((ulong)value);
            return true;
        }
        else
        {
            id = default;
            return false;
        }
    }

    /// <summary>
    /// Creates a <see cref="MeasureId"/> from the specified <see cref="long"/> value.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a valid value.</exception>
    public static MeasureId FromInt64(long value)
    {
        if (!IsValidValue(value))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(value));
        }

        return new MeasureId((ulong)value);
    }

    /// <summary>
    /// Converts a <see cref="long"/> value to a <see cref="MeasureId"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a valid identifier.</exception>
    public static explicit operator MeasureId(long value)
    {
        return FromInt64(value);
    }

    /// <summary>
    /// Returns the underlying value as a <see cref="long"/>.
    /// </summary>
    public long ToInt64()
    {
        unchecked
        {
            return (long)_value;
        }
    }

    /// <summary>
    /// Returns the underlying value as a <see cref="ulong"/>.
    /// </summary>
    public ulong ToUInt64()
    {
        return _value;
    }

    /// <summary>
    /// Converts a <see cref="MeasureId"/> to a <see cref="long"/>.
    /// </summary>
    public static explicit operator long(MeasureId value)
    {
        return (long)value._value;
    }

#pragma warning disable CA5394 // This identifier is a lookup key. It grants no access.
    /// <summary>
    /// Returns a randomly generated <see cref="MeasureId"/> in the inclusive range
    /// <see cref="MinIdValue"/> to <see cref="MaxIdValue"/>.
    /// </summary>
    public static MeasureId GetRandomId()
    {
        return (MeasureId)(ulong)Random.Shared.NextInt64((long)MinIdValue, (long)MaxIdValue + 1);
    }
#pragma warning restore CA5394 // Do not use insecure randomness

    /// <summary>
    /// Derives a <see cref="MeasureId"/> from the specified URI.
    /// </summary>
    /// <param name="urn">The URI from which to derive the identifier.</param>
    public static MeasureId FromUri(Uri urn)
    {
        ArgumentNullException.ThrowIfNull(urn);
        return (MeasureId)ObservationsHashedId.FromUri(urn, MinIdValue, MaxIdValue);
    }

    /// <summary>
    /// Derives a <see cref="MeasureId"/> from the specified URI.
    /// </summary>
    /// <param name="urn">The URI from which to derive the identifier.</param>
    /// <remarks>An absolute URI gives the same identifier as <see cref="FromUri(Uri)"/> gives for that text. Any
    /// other text gives an identifier for the exact text.</remarks>
    public static MeasureId FromUri(ReadOnlySpan<char> urn)
    {
        return (MeasureId)ObservationsHashedId.FromUri(urn, MinIdValue, MaxIdValue);
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic.Values;
using Axiotypic.Values.Primitives;
using Axiotypic.Values.Primitives.Hashing;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// Identifies a directed link between two measures.
/// </summary>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonUInt64ValueConverter<PredecessorId>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct PredecessorId
    : IEquatableValue<PredecessorId, ulong>,
      IUtf8SpanSerializable<PredecessorId>,
      IRepeatableHash64
{
    /// <summary>
    /// The minimum value of a <see cref="PredecessorId"/>.
    /// </summary>
    public const ulong MinIdValue = 100000000001;

    /// <summary>
    /// The maximum value of a <see cref="PredecessorId"/>.
    /// </summary>
    public const ulong MaxIdValue = 999999999999;

    /// <summary>
    /// Gets the maximum length, in characters, of the serialized representation of a <see cref="PredecessorId"/>.
    /// </summary>
    public static int MaxSerializedCharLength => 16;

    /// <summary>
    /// Gets the maximum length, in bytes, of the serialized representation of a <see cref="PredecessorId"/>.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Initializes a new <see cref="PredecessorId"/> from the specified value.
    /// </summary>
    /// <param name="value">The underlying identifier value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is less than
    /// <see cref="MinIdValue"/> or greater than <see cref="MaxIdValue"/>.</exception>
    public PredecessorId(ulong value) : this(value, false)
    {
    }

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="PredecessorId"/> value.
    /// </summary>
    public static bool IsValidValue(ulong value)
    {
        return value is <= MaxIdValue and >= MinIdValue;
    }

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="PredecessorId"/> value.
    /// </summary>
    public static bool IsValidValue(long value)
    {
        return value is <= ((long)MaxIdValue) and >= ((long)MinIdValue);
    }

    /// <summary>
    /// Attempts to create a <see cref="PredecessorId"/> from the specified <see cref="long"/> value.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    /// <param name="id">When this method returns, contains the resulting <see cref="PredecessorId"/>
    /// if conversion succeeded, or the default value otherwise.</param>
    /// <returns><see langword="true"/> if conversion succeeded; otherwise, <see langword="false"/>.</returns>
    public static bool TryFromInt64(long value, out PredecessorId id)
    {
        if (IsValidValue(value))
        {
            id = new PredecessorId((ulong)value);
            return true;
        }
        else
        {
            id = default;
            return false;
        }
    }

    /// <summary>
    /// Creates a <see cref="PredecessorId"/> from the specified <see cref="long"/> value.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a valid value.</exception>
    public static PredecessorId FromInt64(long value)
    {
        if (!IsValidValue(value))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(value));
        }

        return new PredecessorId((ulong)value);
    }

    /// <summary>
    /// Converts a <see cref="long"/> value to a <see cref="PredecessorId"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a valid identifier.</exception>
    public static explicit operator PredecessorId(long value)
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
    /// Converts a <see cref="PredecessorId"/> to a <see cref="long"/>.
    /// </summary>
    public static explicit operator long(PredecessorId value)
    {
        return (long)value._value;
    }

#pragma warning disable CA5394 // This identifier is a lookup key. It grants no access.
    /// <summary>
    /// Returns a randomly generated <see cref="PredecessorId"/> in the inclusive range
    /// <see cref="MinIdValue"/> to <see cref="MaxIdValue"/>.
    /// </summary>
    public static PredecessorId GetRandomId()
    {
        return (PredecessorId)(ulong)Random.Shared.NextInt64((long)MinIdValue, (long)MaxIdValue + 1);
    }
#pragma warning restore CA5394 // Do not use insecure randomness

    /// <summary>
    /// Derives a <see cref="PredecessorId"/> from the specified URI.
    /// </summary>
    /// <param name="urn">The URI from which to derive the identifier.</param>
    public static PredecessorId FromUri(Uri urn)
    {
        ArgumentNullException.ThrowIfNull(urn);
        return (PredecessorId)ObservationsHashedId.FromUri(urn, MinIdValue, MaxIdValue);
    }

    /// <summary>
    /// Derives a <see cref="PredecessorId"/> from the specified URI.
    /// </summary>
    /// <param name="urn">The URI from which to derive the identifier.</param>
    /// <remarks>An absolute URI gives the same identifier as <see cref="FromUri(Uri)"/> gives for that text. Any
    /// other text gives an identifier for the exact text.</remarks>
    public static PredecessorId FromUri(ReadOnlySpan<char> urn)
    {
        return (PredecessorId)ObservationsHashedId.FromUri(urn, MinIdValue, MaxIdValue);
    }

    /// <summary>
    /// Derives a <see cref="PredecessorId"/> for a directed link from the measure identified by
    /// <paramref name="head"/> to the measure identified by <paramref name="tail"/>.
    /// </summary>
    public static PredecessorId FromMeasures(Uri head, Uri tail)
    {
        ArgumentNullException.ThrowIfNull(head);
        ArgumentNullException.ThrowIfNull(tail);
        return FromMeasures(MeasureId.FromUri(head), MeasureId.FromUri(tail));
    }

    /// <summary>
    /// Derives a <see cref="PredecessorId"/> for a directed link from the measure identified by
    /// <paramref name="head"/> to the measure identified by <paramref name="tail"/>.
    /// </summary>
    /// <exception cref="ArgumentException">An identifier is uninitialized.</exception>
    public static PredecessorId FromMeasures(MeasureId head, MeasureId tail)
    {
        EnsureInitialized(head, nameof(head));
        EnsureInitialized(tail, nameof(tail));
        Span<byte> b = stackalloc byte[16];
        BinaryPrimitives.WriteUInt64LittleEndian(b, head.ToUInt64());
        BinaryPrimitives.WriteUInt64LittleEndian(b[8..], tail.ToUInt64());
        return (PredecessorId)ObservationsHashedId.FromBytes(b, MinIdValue, MaxIdValue);
    }

    private static void EnsureInitialized(MeasureId id, string argument)
    {
        if (id == default)
        {
            throw new ArgumentException("A link requires two initialized measure identifiers.", argument);
        }
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

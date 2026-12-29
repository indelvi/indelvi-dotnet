// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Hashing;
using Axiotypic.Values;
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

    /// <summary>Gets whether this value is initialized and can be serialized.</summary>
    public bool IsInitialized => _value != 0;

    /// <summary>Returns the value's text, or <c>&lt;uninitialized&gt;</c> for diagnostics if this is the default.</summary>
    public override string ToString()
    {
        return IsInitialized ? ToString(null, null) : "<uninitialized>";
    }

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

    /// <summary>Creates a <see cref="PredecessorId"/> from an unsigned integer.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside the valid identifier range.</exception>
    public static PredecessorId FromUInt64(ulong value)
    {
        return FromValue(value);
    }

    /// <summary>Attempts to create a <see cref="PredecessorId"/> from an unsigned integer.</summary>
    /// <param name="value">The identifier value.</param>
    /// <param name="id">The identifier on success, or its default value on failure.</param>
    /// <returns>Whether the value is within the valid identifier range.</returns>
    public static bool TryFromUInt64(ulong value, out PredecessorId id)
    {
        return TryFromValue(value, out id);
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
    /// Returns the value as a <see cref="long"/>, or zero for an uninitialized identifier.
    /// </summary>
    public long ToInt64()
    {
        unchecked
        {
            return (long)_value;
        }
    }

    /// <summary>
    /// Returns the value as a <see cref="ulong"/>, or zero for an uninitialized identifier.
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

    /// <summary>
    /// Returns a randomly generated <see cref="PredecessorId"/> in the inclusive range
    /// <see cref="MinIdValue"/> to <see cref="MaxIdValue"/>.
    /// </summary>
    public static PredecessorId GetRandomId()
    {
        return (PredecessorId)IdentifierValue.GetRandom(MinIdValue, MaxIdValue);
    }

    /// <summary>
    /// Derives a <see cref="PredecessorId"/> from the specified URI.
    /// </summary>
    /// <param name="uri">The URI from which to derive the identifier.</param>
    /// <exception cref="ArgumentNullException"><paramref name="uri"/> is <see langword="null"/>.</exception>
    public static PredecessorId FromUri(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return (PredecessorId)ObservationsHashedId.FromUri(uri, MinIdValue, MaxIdValue);
    }

    /// <summary>
    /// Derives a <see cref="PredecessorId"/> from the specified URI.
    /// </summary>
    /// <param name="uri">The URI text from which to derive the identifier.</param>
    /// <remarks>Text starting with a slash is hashed as written on every platform. Otherwise, an absolute URI
    /// gives the same identifier as <see cref="FromUri(Uri)"/>. Other text is hashed as written.</remarks>
    public static PredecessorId FromUri(ReadOnlySpan<char> uri)
    {
        return (PredecessorId)ObservationsHashedId.FromUri(uri, MinIdValue, MaxIdValue);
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
        return (PredecessorId)IdentifierValue.FromBytes(MinIdValue, MaxIdValue, b);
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

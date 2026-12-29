// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Hashing;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// A value used to identify an <see cref="IObservation"/>.
/// </summary>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonUInt64ValueConverter<ObservationId>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct ObservationId
    : IEquatableValue<ObservationId, ulong>,
      IUtf8SpanSerializable<ObservationId>,
      IRepeatableHash64
{
    /// <summary>
    /// The minimum value of an <see cref="ObservationId"/>.
    /// </summary>
    public const ulong MinIdValue = 1;

    /// <summary>
    /// The maximum value of an <see cref="ObservationId"/>.
    /// </summary>
    public const ulong MaxIdValue = ObservationsNumberHelper.MaxJsonSafeInteger;

    /// <summary>
    /// Gets the maximum length, in characters, of the serialized representation of an <see cref="ObservationId"/>.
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
    /// Gets the maximum length, in bytes, of the serialized representation of an <see cref="ObservationId"/>.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Initializes a new <see cref="ObservationId"/> from the specified value.
    /// </summary>
    /// <param name="value">The underlying identifier value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is less than
    /// <see cref="MinIdValue"/> or greater than <see cref="MaxIdValue"/>.</exception>
    public ObservationId(ulong value) : this(value, false)
    {
    }

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="ObservationId"/> value.
    /// </summary>
    public static bool IsValidValue(ulong value)
    {
        return value is <= MaxIdValue and >= MinIdValue;
    }

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="ObservationId"/> value.
    /// </summary>
    public static bool IsValidValue(long value)
    {
        return value is <= ((long)MaxIdValue) and >= ((long)MinIdValue);
    }

    /// <summary>
    /// Attempts to create an <see cref="ObservationId"/> from the specified <see cref="long"/> value.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    /// <param name="id">When this method returns, contains the resulting <see cref="ObservationId"/>
    /// if conversion succeeded, or the default value otherwise.</param>
    /// <returns><see langword="true"/> if conversion succeeded; otherwise, <see langword="false"/>.</returns>
    public static bool TryFromInt64(long value, out ObservationId id)
    {
        if (IsValidValue(value))
        {
            id = new ObservationId((ulong)value);
            return true;
        }
        else
        {
            id = default;
            return false;
        }
    }

    /// <summary>
    /// Creates an <see cref="ObservationId"/> from the specified <see cref="long"/> value.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a valid value.</exception>
    public static ObservationId FromInt64(long value)
    {
        if (!IsValidValue(value))
        {
            ThrowHelper.ThrowArgumentOutOfRangeException(nameof(value));
        }

        return new ObservationId((ulong)value);
    }

    /// <summary>Creates a <see cref="ObservationId"/> from an unsigned integer.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside the valid identifier range.</exception>
    public static ObservationId FromUInt64(ulong value)
    {
        return FromValue(value);
    }

    /// <summary>Attempts to create a <see cref="ObservationId"/> from an unsigned integer.</summary>
    /// <param name="value">The identifier value.</param>
    /// <param name="id">The identifier on success, or its default value on failure.</param>
    /// <returns>Whether the value is within the valid identifier range.</returns>
    public static bool TryFromUInt64(ulong value, out ObservationId id)
    {
        return TryFromValue(value, out id);
    }

    /// <summary>
    /// Converts a <see cref="long"/> value to an <see cref="ObservationId"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a valid identifier.</exception>
    public static explicit operator ObservationId(long value)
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

    /// <summary>Returns the value as a <see cref="ulong"/>, or zero for an uninitialized identifier.</summary>
    public ulong ToUInt64()
    {
        return _value;
    }

    /// <summary>
    /// Supports published versions of <c>Indelvi.Observations</c>. Do not use it in other code.
    /// </summary>
    /// <remarks>
    /// Version 0.2.0-preview.1 calls this method. Without it that version fails with
    /// <see cref="MissingMethodException"/> once an application restores a later version of this package.
    /// </remarks>
    [Obsolete("Call ToInt64() on the identifier.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static long ToInt64(ObservationId value)
    {
        return value.ToInt64();
    }

    /// <summary>
    /// Converts an <see cref="ObservationId"/> to a <see cref="long"/>.
    /// </summary>
    public static explicit operator long(ObservationId value)
    {
        return value.ToInt64();
    }

    /// <summary>
    /// Returns a randomly generated <see cref="ObservationId"/> in the inclusive range
    /// <see cref="MinIdValue"/> to <see cref="MaxIdValue"/>.
    /// </summary>
    public static ObservationId GetRandomId()
    {
        return (ObservationId)IdentifierValue.GetRandom(MinIdValue, MaxIdValue);
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

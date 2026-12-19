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
/// A value that expresses a ratio as a signed value in the inclusive range -1 to 1.
/// </summary>
/// <remarks>
/// The value can be negative, so it is not a part of a whole. Use <see cref="Proportion"/> for a
/// value in the range 0 to 1. The name differs from <see cref="MeasurementLevel.Ratio"/>, which is
/// a level of measurement and not a kind of value.
/// </remarks>
[DivisibleValue]
[JsonConverter(typeof(JsonDecimalValueConverter<SignedRatio>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct SignedRatio
    : IDivisibleValue<SignedRatio, decimal>,
      IUtf8SpanSerializable<SignedRatio>,
      IRepeatableHash64,
      IObservationValue
{
    /// <summary>
    /// Gets the maximum length, in characters, of the serialized representation of a <see cref="SignedRatio"/>.
    /// </summary>
    public static int MaxSerializedCharLength => 32;

    /// <summary>
    /// Gets the maximum length, in bytes, of the serialized representation of a <see cref="SignedRatio"/>.
    /// </summary>
    public static int MaxSerializedByteLength => 32;

    /// <summary>
    /// Gets a <see cref="SignedRatio"/> representing zero.
    /// </summary>
    public static SignedRatio Zero { get; } = new(0);

    /// <inheritdoc/>
    public MeasurementValueType ValueType => Observations.MeasurementValueType.SignedRatio;

    /// <inheritdoc/>
    public MeasurementLevel StrongestLevel => MeasurementLevel.Absolute;

    /// <summary>
    /// Initializes a new <see cref="SignedRatio"/> from the specified value.
    /// </summary>
    /// <param name="value">The underlying value, in the inclusive range -1 to 1.</param>
    public SignedRatio(decimal value) : this(value, false) { }

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="SignedRatio"/> value.
    /// </summary>
    public static bool IsValidValue(decimal value)
    {
        return value is >= -1m and <= 1m;
    }

    /// <summary>
    /// Returns this ratio expressed as a <see cref="Percent"/>.
    /// </summary>
    public Percent ToPercent()
    {
        return (Percent)(_value * 100m);
    }

    /// <summary>
    /// Converts a <see cref="Percent"/> to a <see cref="SignedRatio"/>.
    /// </summary>
    public static explicit operator SignedRatio(Percent value)
    {
        return FromPercent(value);
    }

    /// <summary>
    /// Returns the specified <see cref="Percent"/> expressed as a <see cref="SignedRatio"/>.
    /// </summary>
    public static SignedRatio FromPercent(Percent value)
    {
        return new((decimal)value / 100m);
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(ObservationsNumberHelper.NormalizeForHash(_value));
    }

    bool IObservationValue.GetBinary()
    {
        return IObservationValue.ThrowValueMismatchException<bool>();
    }

    byte IObservationValue.GetCategory()
    {
        return IObservationValue.ThrowValueMismatchException<byte>();
    }

    ulong IObservationValue.GetCount()
    {
        return IObservationValue.ThrowValueMismatchException<ulong>();
    }

    decimal IObservationValue.GetAmount()
    {
        return IObservationValue.ThrowValueMismatchException<decimal>();
    }

    /// <inheritdoc/>
    public decimal GetSignedRatio()
    {
        return _value;
    }

    decimal IObservationValue.GetProportion()
    {
        return IObservationValue.ThrowValueMismatchException<decimal>();
    }
}

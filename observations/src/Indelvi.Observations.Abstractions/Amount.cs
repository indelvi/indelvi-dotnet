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
/// A (non-negative) amount.
/// </summary>
[DivisibleValue]
[JsonConverter(typeof(JsonDecimalValueConverter<Amount>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct Amount
    : IDivisibleValue<Amount, decimal>,
      IUtf8SpanSerializable<Amount>,
      IRepeatableHash64,
      IObservationValue
{
    /// <inheritdoc/>
    public static int MaxSerializedCharLength => 32;

    /// <inheritdoc/>
    public static int MaxSerializedByteLength => 32;

    /// <summary>
    /// An <see cref="Amount"/> with the value zero.
    /// </summary>
    public static Amount Zero { get; } = new(decimal.Zero);

    /// <summary>
    /// Initializes a new <see cref="Amount"/> with the specified value.
    /// </summary>
    /// <param name="value">The amount value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative or greater than
    /// <see cref="IObservationValue.MaxAmount"/>.</exception>
    public Amount(decimal value) : this(value, false) { }

    /// <summary>
    /// Initializes a new <see cref="Amount"/> from the specified <see cref="Half"/> value.
    /// </summary>
    /// <param name="value">The amount value.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative.</exception>
    /// <exception cref="OverflowException"><paramref name="value"/> is infinite or not a number.</exception>
    public Amount(Half value) : this((decimal)value) { }

    /// <inheritdoc/>
    public MeasurementValueType ValueType => MeasurementValueType.Amount;

    /// <inheritdoc/>
    public MeasurementLevel StrongestLevel => MeasurementLevel.Ratio;

    /// <inheritdoc/>
    public static bool IsValidValue(decimal value)
    {
        return value >= Zero._value && value <= IObservationValue.MaxAmount;
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(ObservationsNumberHelper.NormalizeForHash(_value));
    }

    /// <inheritdoc/>
    public decimal GetAmount()
    {
        return _value;
    }
}

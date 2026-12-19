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
/// A value that expresses a part of a whole, or a degree of membership, in the inclusive range
/// 0 to 1.
/// </summary>
/// <remarks>
/// A proportion cannot be negative. Use <see cref="SignedRatio"/> for a value in the range -1 to 1.
/// </remarks>
[ComparableValue]
[JsonConverter(typeof(JsonDecimalValueConverter<Proportion>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct Proportion
    : IComparableValue<Proportion, decimal>,
      IUtf8SpanSerializable<Proportion>,
      IRepeatableHash64,
      IObservationValue
{
    /// <summary>
    /// Gets the maximum length, in characters, of the serialized representation of a <see cref="Proportion"/>.
    /// </summary>
    public static int MaxSerializedCharLength => 32;

    /// <summary>
    /// Gets the maximum length, in bytes, of the serialized representation of a <see cref="Proportion"/>.
    /// </summary>
    public static int MaxSerializedByteLength => 32;

    /// <summary>
    /// Gets a <see cref="Proportion"/> representing none of the whole.
    /// </summary>
    public static Proportion Zero { get; } = new(IObservationValue.MinProportion);

    /// <summary>
    /// Gets a <see cref="Proportion"/> representing the whole.
    /// </summary>
    public static Proportion One { get; } = new(IObservationValue.MaxProportion);

    /// <inheritdoc/>
    public MeasurementValueType ValueType => MeasurementValueType.Proportion;

    /// <inheritdoc/>
    public MeasurementLevel StrongestLevel => MeasurementLevel.Absolute;

    /// <summary>
    /// Initializes a new <see cref="Proportion"/> from the specified value.
    /// </summary>
    /// <param name="value">The underlying value, in the inclusive range 0 to 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is less than 0 or
    /// greater than 1.</exception>
    public Proportion(decimal value) : this(value, false) { }

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="Proportion"/> value.
    /// </summary>
    public static bool IsValidValue(decimal value)
    {
        return value is >= IObservationValue.MinProportion and <= IObservationValue.MaxProportion;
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

    decimal IObservationValue.GetSignedRatio()
    {
        return IObservationValue.ThrowValueMismatchException<decimal>();
    }

    /// <inheritdoc/>
    public decimal GetProportion()
    {
        return _value;
    }
}

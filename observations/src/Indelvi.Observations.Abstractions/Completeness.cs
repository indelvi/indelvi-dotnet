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
/// A rating of completeness.
/// </summary>
[ComparableValue(RejectDefault = true)]
[JsonConverter(typeof(JsonByteValueConverter<Completeness>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct Completeness
    : IComparableValue<Completeness, byte>,
      IUtf8SpanSerializable<Completeness>,
      IRepeatableHash64,
      IObservationValue
{
    static bool IObservationValue.IsDefaultValid => false;

    private const byte PartialValue = 10;
    private const byte DevelopingValue = 50;
    private const byte CompleteValue = 90;

    /// <inheritdoc/>
    public static int MaxSerializedCharLength => 2;

    /// <inheritdoc/>
    public static int MaxSerializedByteLength => 2;

    /// <inheritdoc/>
    public MeasurementValueType ValueType => MeasurementValueType.Category;

    /// <inheritdoc/>
    public MeasurementLevel StrongestLevel => MeasurementLevel.Ordinal;

    /// <inheritdoc/>
    public static bool IsValidValue(byte value)
    {
        return value is PartialValue or DevelopingValue or CompleteValue;
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }

    bool IObservationValue.GetBinary()
    {
        return IObservationValue.ThrowValueMismatchException<bool>();
    }

    /// <inheritdoc/>
    public byte GetCategory()
    {
        return _value;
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

    decimal IObservationValue.GetProportion()
    {
        return IObservationValue.ThrowValueMismatchException<decimal>();
    }

    /// <summary>
    /// Indicates that the subject is partially complete.
    /// </summary>
    public static Completeness Partial => new(PartialValue);

    /// <summary>
    /// Indicates that the subject is developing toward completeness.
    /// </summary>
    public static Completeness Developing => new(DevelopingValue);

    /// <summary>
    /// Indicates that the subject is complete.
    /// </summary>
    public static Completeness Complete => new(CompleteValue);
}

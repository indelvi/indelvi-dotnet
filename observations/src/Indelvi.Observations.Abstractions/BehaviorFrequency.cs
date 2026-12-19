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
/// A rating of the frequency of an emerging behavior.
/// </summary>
[ComparableValue]
[JsonConverter(typeof(JsonByteValueConverter<BehaviorFrequency>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct BehaviorFrequency
    : IComparableValue<BehaviorFrequency, byte>,
      IUtf8SpanSerializable<BehaviorFrequency>,
      IRepeatableHash64,
      IObservationValue
{
    private const byte NeverValue = 0;
    private const byte EmergingValue = 10;
    private const byte DevelopingValue = 50;
    private const byte AchievedValue = 90;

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
        return value is NeverValue or EmergingValue or DevelopingValue or AchievedValue;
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
    /// Behavior is not observed.
    /// </summary>
    public static BehaviorFrequency Never => new(NeverValue);

    /// <summary>
    /// Behavior is observed for the first time.
    /// </summary>
    public static BehaviorFrequency Emerging => new(EmergingValue);

    /// <summary>
    /// Behavior is observed sometimes.
    /// </summary>
    public static BehaviorFrequency Developing => new(DevelopingValue);

    /// <summary>
    /// Behavior occurs often/usually.
    /// </summary>
    public static BehaviorFrequency Achieved => new(AchievedValue);
}

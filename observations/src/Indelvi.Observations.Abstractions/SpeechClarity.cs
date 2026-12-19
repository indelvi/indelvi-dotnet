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
/// A rating of speech clarity.
/// </summary>
[ComparableValue(RejectDefault = true)]
[JsonConverter(typeof(JsonByteValueConverter<SpeechClarity>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct SpeechClarity
    : IComparableValue<SpeechClarity, byte>,
      IUtf8SpanSerializable<SpeechClarity>,
      IRepeatableHash64,
      IObservationValue
{
    static bool IObservationValue.IsDefaultValid => false;

    private const byte UnclearValue = 10;
    private const byte DevelopingValue = 50;
    private const byte ClearValue = 90;

    /// <summary>
    /// Gets the maximum length, in characters, of the serialized representation of a <see cref="SpeechClarity"/>.
    /// </summary>
    public static int MaxSerializedCharLength => 2;

    /// <summary>
    /// Gets the maximum length, in bytes, of the serialized representation of a <see cref="SpeechClarity"/>.
    /// </summary>
    public static int MaxSerializedByteLength => 2;

    /// <inheritdoc/>
    public MeasurementValueType ValueType => MeasurementValueType.Category;

    /// <inheritdoc/>
    public MeasurementLevel StrongestLevel => MeasurementLevel.Ordinal;

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="SpeechClarity"/> value.
    /// </summary>
    public static bool IsValidValue(byte value)
    {
        return value is UnclearValue or DevelopingValue or ClearValue;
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
    /// Sometimes recognizable to familiar listeners, but unclear and usually not
    /// recognised by unfamiliar listeners.
    /// </summary>
    public static SpeechClarity Unclear => new(UnclearValue);

    /// <summary>
    /// Clarity is improving, but still not ideal: mostly understood by familiar listeners, but
    /// only occasionally recognised by unfamiliar listeners.
    /// </summary>
    public static SpeechClarity Developing => new(DevelopingValue);

    /// <summary>
    /// Clear and mostly understood by familiar and unfamiliar listeners.
    /// </summary>
    public static SpeechClarity Clear => new(ClearValue);
}

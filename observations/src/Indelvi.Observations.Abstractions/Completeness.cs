// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Hashing;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// A rating of completeness.
/// </summary>
[ComparableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonByteValueConverter<Completeness>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct Completeness
    : IComparableValue<Completeness, byte>,
      IUtf8SpanSerializable<Completeness>,
      IRepeatableHash64,
      IParameterizedMeasureValue
{
    static bool IObservationValue.IsDefaultValid => false;

    private const byte PartialValue = 10;
    private const byte DevelopingValue = 50;
    private const byte CompleteValue = 90;

    /// <inheritdoc/>
    public static int MaxSerializedCharLength => 2;

    /// <summary>Gets whether this value is initialized and can be serialized.</summary>
    public bool IsInitialized => _value != 0;

    /// <summary>Returns the value's text, or <c>&lt;uninitialized&gt;</c> for diagnostics if this is the default.</summary>
    public override string ToString()
    {
        return IsInitialized ? ToString(null, null) : "<uninitialized>";
    }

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

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The rating is uninitialized.</exception>
    public byte GetCategory()
    {
        return (byte)this;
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

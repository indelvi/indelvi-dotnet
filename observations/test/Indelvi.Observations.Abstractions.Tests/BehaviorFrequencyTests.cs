// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class BehaviorFrequencyTests
{
    public static TheoryData<byte> ValidOrdinals { get; } = [0, 10, 50, 90];

    public static TheoryData<BehaviorFrequency> AllValues { get; } =
    [
        BehaviorFrequency.Never,
        BehaviorFrequency.Emerging,
        BehaviorFrequency.Developing,
        BehaviorFrequency.Achieved,
    ];

    [Theory]
    [MemberData(nameof(ValidOrdinals))]
    public void SerializesToNumber(byte value)
    {
        var frequency = BehaviorFrequency.FromValue(value);
        var json = JsonSerializer.Serialize(frequency);
        Assert.Equal(value.ToString(CultureInfo.InvariantCulture), json);
    }

    [Theory]
    [MemberData(nameof(AllValues))]
    public void CanRoundtripJson(BehaviorFrequency value)
    {
        var json = JsonSerializer.Serialize(value);
        var deserialized = JsonSerializer.Deserialize<BehaviorFrequency>(json);
        Assert.Equal(value, deserialized);
    }

    [Theory]
    [MemberData(nameof(AllValues))]
    public void GetCategory_ReturnsUnderlyingByte(BehaviorFrequency value)
    {
        Assert.Equal((byte)value, value.GetCategory());
    }

    [Fact]
    public void StaticMembers_HaveExpectedCodes()
    {
        Assert.Equal((byte)0, BehaviorFrequency.Never.GetCategory());
        Assert.Equal((byte)10, BehaviorFrequency.Emerging.GetCategory());
        Assert.Equal((byte)50, BehaviorFrequency.Developing.GetCategory());
        Assert.Equal((byte)90, BehaviorFrequency.Achieved.GetCategory());
    }

    [Theory]
    [MemberData(nameof(ValidOrdinals))]
    public void IsValidValue_ReturnsTrueForKnownCodes(byte value)
    {
        Assert.True(BehaviorFrequency.IsValidValue(value));
    }

    [Theory]
    [InlineData((byte)1)]
    [InlineData((byte)11)]
    [InlineData((byte)49)]
    [InlineData((byte)91)]
    [InlineData(byte.MaxValue)]
    public void IsValidValue_ReturnsFalseForUnknownOrdinals(byte value)
    {
        Assert.False(BehaviorFrequency.IsValidValue(value));
    }

    [Fact]
    public void ValueType_IsCategory()
    {
        Assert.Equal(MeasurementValueType.Category, BehaviorFrequency.Developing.ValueType);
    }

    [Fact]
    public void GetBinary_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = BehaviorFrequency.Developing;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetBinary());
    }

    [Fact]
    public void GetCount_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = BehaviorFrequency.Developing;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetCount());
    }

    [Fact]
    public void GetAmount_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = BehaviorFrequency.Developing;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetAmount());
    }

    [Fact]
    public void GetSignedRatio_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = BehaviorFrequency.Developing;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetSignedRatio());
    }

    [Fact]
    public void GetProportion_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = BehaviorFrequency.Developing;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetProportion());
    }

    [Theory]
    [MemberData(nameof(AllValues))]
    public void GetRepeatableHashCode_IsStableAcrossInstances(BehaviorFrequency value)
    {
        var copy = BehaviorFrequency.FromValue((byte)value);
        Assert.Equal(value.GetRepeatableHashCode(), copy.GetRepeatableHashCode());
    }

    [Fact]
    public void GetRepeatableHashCode_DistinguishesByValue()
    {
        Assert.NotEqual(
            BehaviorFrequency.Emerging.GetRepeatableHashCode(),
            BehaviorFrequency.Achieved.GetRepeatableHashCode());
    }

    [Fact]
    public void Equality_SameValue_Equal()
    {
        Assert.Equal(BehaviorFrequency.Developing, BehaviorFrequency.FromValue(50));
    }

    [Fact]
    public void Equality_DifferentValue_NotEqual()
    {
        Assert.NotEqual(BehaviorFrequency.Never, BehaviorFrequency.Achieved);
    }
}

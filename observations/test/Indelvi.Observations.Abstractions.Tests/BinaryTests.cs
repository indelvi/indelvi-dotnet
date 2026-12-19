// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class BinaryTests
{
    public static TheoryData<Binary> AllValues { get; } = [Binary.False, Binary.True];

    [Theory]
    [MemberData(nameof(AllValues))]
    public void CanRoundtripJson(Binary value)
    {
        var json = JsonSerializer.Serialize(value);
        var deserialized = JsonSerializer.Deserialize<Binary>(json);
        Assert.Equal(value, deserialized);
    }

    [Fact]
    public void True_SerializesAsQuotedDigit()
    {
        var json = JsonSerializer.Serialize(Binary.True);
        Assert.Equal("\"1\"", json);
    }

    [Fact]
    public void False_SerializesAsQuotedDigit()
    {
        var json = JsonSerializer.Serialize(Binary.False);
        Assert.Equal("\"0\"", json);
    }

    [Fact]
    public void FromBoolean_ReturnsTrueOrFalseStatic()
    {
        Assert.Equal(Binary.True, Binary.FromBoolean(true));
        Assert.Equal(Binary.False, Binary.FromBoolean(false));
    }

    [Fact]
    public void ToBoolean_ReturnsExpected()
    {
        Assert.True(Binary.True.ToBoolean());
        Assert.False(Binary.False.ToBoolean());
    }

    [Fact]
    public void ImplicitConversion_ToBool_ReturnsExpected()
    {
        bool asTrue = Binary.True;
        bool asFalse = Binary.False;
        Assert.True(asTrue);
        Assert.False(asFalse);
    }

    [Fact]
    public void ImplicitConversion_FromBool_ReturnsExpected()
    {
        Binary fromTrue = true;
        Binary fromFalse = false;
        Assert.Equal(Binary.True, fromTrue);
        Assert.Equal(Binary.False, fromFalse);
    }

    [Fact]
    public void GetBinary_ReturnsUnderlying()
    {
        Assert.True(Binary.True.GetBinary());
        Assert.False(Binary.False.GetBinary());
    }

    [Fact]
    public void ValueType_IsBinary()
    {
        Assert.Equal(MeasurementValueType.Binary, Binary.True.ValueType);
    }

    [Theory]
    [InlineData((byte)0)]
    [InlineData((byte)1)]
    public void IsValidValue_ReturnsTrueForZeroOrOne(byte value)
    {
        Assert.True(Binary.IsValidValue(value));
    }

    [Theory]
    [InlineData((byte)2)]
    [InlineData(byte.MaxValue)]
    public void IsValidValue_ReturnsFalseForOther(byte value)
    {
        Assert.False(Binary.IsValidValue(value));
    }

    [Fact]
    public void GetCategory_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = Binary.True;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetCategory());
    }

    [Fact]
    public void GetCount_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = Binary.True;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetCount());
    }

    [Fact]
    public void GetAmount_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = Binary.True;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetAmount());
    }

    [Fact]
    public void GetSignedRatio_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = Binary.True;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetSignedRatio());
    }

    [Fact]
    public void GetProportion_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = Binary.True;
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetProportion());
    }

    [Fact]
    public void GetRepeatableHashCode_IsStableAcrossInstances()
    {
        Assert.Equal(Binary.True.GetRepeatableHashCode(), Binary.FromBoolean(true).GetRepeatableHashCode());
    }

    [Fact]
    public void GetRepeatableHashCode_DistinguishesByValue()
    {
        Assert.NotEqual(Binary.True.GetRepeatableHashCode(), Binary.False.GetRepeatableHashCode());
    }

    [Fact]
    public void Default_IsFalseAndStillReads()
    {
        // Binary does not set RejectDefault, so its default is False.
        var value = default(Binary);

        Assert.Equal(Binary.False, value);
        Assert.False(value.ToBoolean());
        Assert.Equal("0", value.ToString());
        Assert.Equal("\"0\"", JsonSerializer.Serialize(value));
    }
}

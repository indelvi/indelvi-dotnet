// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class CountTests
{
    [Theory]
    [InlineData(0uL)]
    [InlineData(1uL)]
    [InlineData(uint.MaxValue)]
    public void CanInitialize(ulong value)
    {
        var count = new Count(value);
        Assert.Equal(value, (ulong)count);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    [InlineData(uint.MaxValue)]
    public void CanSerializeAndDeserialize(uint value)
    {
        var count = new Count(value);
        var json = JsonSerializer.Serialize(count);
        var count2 = JsonSerializer.Deserialize<Count>(json);
        Assert.Equal(count, count2);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    [InlineData(uint.MaxValue)]
    public void SerializesToNumber(uint value)
    {
        var count = new Count(value);
        var json = JsonSerializer.Serialize(count);
        Assert.Equal(value.ToString(CultureInfo.InvariantCulture), json);
    }

    [Fact]
    public void MaxSerializedCharLength_IsAtLeastAsLongAsMaxValue()
    {
        var maxValueLength = Count.MaxValue.ToString(CultureInfo.InvariantCulture).Length;
        Assert.True(
            Count.MaxSerializedCharLength >= maxValueLength,
            $"MaxSerializedCharLength ({Count.MaxSerializedCharLength}) must be >= "
            + $"length of MaxValue string ({maxValueLength})");
    }

    [Fact]
    public void MaxSerializedByteLength_IsAtLeastAsLongAsMaxValue()
    {
        var maxValueLength = Count.MaxValue.ToString(CultureInfo.InvariantCulture).Length;
        Assert.True(
            Count.MaxSerializedByteLength >= maxValueLength,
            $"MaxSerializedByteLength ({Count.MaxSerializedByteLength}) must be >= "
            + $"length of MaxValue string ({maxValueLength})");
    }

    [Fact]
    public void FromValue_NegativeInt_ThrowsArgumentOutOfRangeException()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Count.FromValue(-1));
    }

    [Fact]
    public void ExplicitCast_NegativeInt_ThrowsArgumentOutOfRangeException()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => (Count)(-1));
    }

    [Fact]
    public void FromValue_NegativeLong_ThrowsArgumentOutOfRangeException()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Count.FromValue(-1L));
    }

    [Fact]
    public void TryFromValue_NegativeInt_ReturnsFalse()
    {
        Assert.False(Count.TryFromValue(-1, out _));
    }

    [Fact]
    public void TryFromValue_NegativeLong_ReturnsFalse()
    {
        Assert.False(Count.TryFromValue(-1L, out _));
    }

    [Fact]
    public void Default_IsZeroAndStillReads()
    {
        // Count does not set RejectDefault, so its default is Zero.
        var value = default(Count);

        Assert.Equal(Count.Zero, value);
        Assert.Equal("0", value.ToString());
        Assert.Equal(0uL, (ulong)value);
        Assert.Equal("0", JsonSerializer.Serialize(value));
        Assert.Equal(new Count(2), value + new Count(2));
    }
}

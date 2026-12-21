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
        var maxValueLength = Count.MaxCountValue.ToString(CultureInfo.InvariantCulture).Length;
        Assert.True(
            Count.MaxSerializedCharLength >= maxValueLength,
            $"MaxSerializedCharLength ({Count.MaxSerializedCharLength}) must be >= "
            + $"length of MaxValue string ({maxValueLength})");
    }

    [Fact]
    public void MaxSerializedByteLength_IsAtLeastAsLongAsMaxValue()
    {
        var maxValueLength = Count.MaxCountValue.ToString(CultureInfo.InvariantCulture).Length;
        Assert.True(
            Count.MaxSerializedByteLength >= maxValueLength,
            $"MaxSerializedByteLength ({Count.MaxSerializedByteLength}) must be >= "
            + $"length of MaxValue string ({maxValueLength})");
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData((long)Count.MaxCountValue + 1)]
    public void OutOfRangeLong_IsRejected(long value)
    {
        Assert.False(Count.TryFromValue(value, out _));
        _ = Assert.Throws<ArgumentOutOfRangeException>(nameof(value), () => Count.FromValue(value));
        _ = Assert.Throws<ArgumentOutOfRangeException>(nameof(value), () => (Count)value);
    }

    [Fact]
    public void NegativeInt_IsRejected()
    {
        Assert.False(Count.TryFromValue(-1, out _));
        _ = Assert.Throws<ArgumentOutOfRangeException>("value", () => Count.FromValue(-1));
        _ = Assert.Throws<ArgumentOutOfRangeException>("value", () => (Count)(-1));
    }

    [Fact]
    public void MaxValue_IsAcceptedAndDoesNotFitAnInt()
    {
        var count = new Count(Count.MaxCountValue);

        Assert.Equal((long)Count.MaxCountValue, (long)count);
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new Count(Count.MaxCountValue + 1));
        _ = Assert.Throws<OverflowException>(() => (int)count);
    }

    [Fact]
    public void MaxValueAndZero_AreCounts()
    {
        Assert.Equal(new Count(Count.MaxCountValue), Count.MaxValue);
        Assert.Equal(new Count(0u), Count.Zero);
        Assert.Equal(9_007_199_254_740_991ul, Count.MaxCountValue);
    }

    [Fact]
    public void Arithmetic_OutsideTheRange_Throws()
    {
        // The exact product is 2^64, which wraps to zero in unchecked arithmetic.
        var large = new Count(1UL << 32);

        _ = Assert.Throws<OverflowException>(() => large * large);
        _ = Assert.Throws<OverflowException>(() => new Count(1) - new Count(2));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new Count(Count.MaxCountValue) + new Count(1));
        Assert.Equal(new Count(1UL << 40), large * new Count(1UL << 8));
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

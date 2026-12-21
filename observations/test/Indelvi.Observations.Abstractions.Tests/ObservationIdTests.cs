// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class ObservationIdTests
{
    [Fact]
    public void SerializesToNumber()
    {
        var id = ObservationId.FromInt64(667420532491);
        var json = JsonSerializer.Serialize(id);
        Assert.Equal("667420532491", json);
    }

    [Fact]
    public void GetRandomId_IsWithinTheRangeOfIds()
    {
        for (var i = 0; i < 1000; i++)
        {
            var id = (ulong)ObservationId.GetRandomId();

            Assert.InRange(id, ObservationId.MinIdValue, ObservationId.MaxIdValue);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData((long)ObservationId.MaxIdValue + 1)]
    public void OutOfRangeValue_IsRejected(long value)
    {
        Assert.False(ObservationId.TryFromInt64(value, out _));
        _ = Assert.Throws<ArgumentOutOfRangeException>(nameof(value), () => ObservationId.FromInt64(value));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new ObservationId((ulong)value));
    }

    [Fact]
    public void MaxIdValue_IsTheLargestJsonSafeInteger()
    {
        Assert.Equal(9_007_199_254_740_991ul, ObservationId.MaxIdValue);
        Assert.Equal(ObservationId.MaxIdValue, Count.MaxCountValue);
    }
}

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

    [Fact]
    public void MaxIdValue_IsTheLargestJsonSafeInteger()
    {
        Assert.Equal(9_007_199_254_740_991ul, ObservationId.MaxIdValue);
        Assert.Equal(ObservationId.MaxIdValue, Count.MaxValue);
    }
}

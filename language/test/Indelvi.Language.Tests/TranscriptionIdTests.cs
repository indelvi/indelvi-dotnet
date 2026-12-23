// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Language;

public sealed class TranscriptionIdTests
{
    [Fact]
    public void SerializesToNumber()
    {
        var value = TranscriptionId.FromUInt64(258089004501ul);
        var json = JsonSerializer.Serialize(value);

        Assert.Equal(value.ToStringInvariant(), json);
        Assert.Equal(value, JsonSerializer.Deserialize<TranscriptionId>(json));
    }

    [Theory]
    [InlineData(100000000001L)]
    [InlineData(999999999999L)]
    public void FromInt64_AcceptsValidRange(long value)
    {
        var id = TranscriptionId.FromInt64(value);

        Assert.Equal(value, id.ToInt64());
        Assert.True(TranscriptionId.TryFromInt64(value, out var tried));
        Assert.Equal(id, tried);
    }

    [Theory]
    [InlineData(100000000001ul)]
    [InlineData(999999999999ul)]
    public void FromUInt64_AcceptsValidRange(ulong value)
    {
        var id = TranscriptionId.FromUInt64(value);

        Assert.Equal(value, id.ToUInt64());
    }

    [Fact]
    public void ToInt64_RoundTripsViaFromInt64()
    {
        var id = TranscriptionId.FromUInt64(258089004501ul);

        Assert.Equal(id, TranscriptionId.FromInt64(id.ToInt64()));
    }

    [Fact]
    public void ToUInt64_RoundTripsViaFromUInt64()
    {
        var id = TranscriptionId.FromUInt64(258089004501ul);

        Assert.Equal(id, TranscriptionId.FromUInt64(id.ToUInt64()));
    }

    [Theory]
    [InlineData(100000000000L)]
    [InlineData(1000000000000L)]
    public void FromInt64_RejectsOutOfRangeValue(long value)
    {
        Assert.False(TranscriptionId.TryFromInt64(value, out var id));
        Assert.Equal(default, id);
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TranscriptionId.FromInt64(value));
    }

    [Theory]
    [InlineData(100000000000ul)]
    [InlineData(1000000000000ul)]
    public void FromUInt64_RejectsOutOfRangeValue(ulong value)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => TranscriptionId.FromUInt64(value));
    }
}

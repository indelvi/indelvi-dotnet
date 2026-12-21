// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class UnixTimeMillisecondsJsonConverterTests
{
    private static readonly JsonSerializerOptions s_options = new()
    {
        Converters = { new UnixTimeMillisecondsJsonConverter() },
    };

    [Fact]
    public void Write_WritesUnixMilliseconds()
    {
        var time = new DateTimeOffset(2026, 12, 2, 10, 30, 15, 123, TimeSpan.Zero).AddTicks(4567);

        var json = JsonSerializer.Serialize(time, s_options);

        Assert.Equal("1796207415123", json);
    }

    [Fact]
    public void Read_ReadsUnixMillisecondsAsUtc()
    {
        var time = JsonSerializer.Deserialize<DateTimeOffset>("1795509015123", s_options);

        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1795509015123), time);
        Assert.Equal(TimeSpan.Zero, time.Offset);
    }

    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(-62135596800001)]
    [InlineData(253402300800000)]
    [InlineData(long.MaxValue)]
    public void Read_OutOfRange_ThrowsJsonException(long milliseconds)
    {
        var json = milliseconds.ToString(CultureInfo.InvariantCulture);

        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DateTimeOffset>(json, s_options));
    }
}

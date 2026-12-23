// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Speech.Serialization;

public sealed class JsonReadLimitTests
{
    // Each case has its own length, because a buffer that one case returned to the pool would hide the cost of another.
    [Theory]
    [InlineData(typeof(SpeechSymbol), 1 << 21)]
    [InlineData(typeof(SpeechSound), 1 << 22)]
    public void ALongString_IsRejectedWithoutABufferOfItsLength(Type type, int length)
    {
        Assert.NotNull(JsonSerializer.Deserialize("\"p\"", type));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("\"pppppppppppppppppp\"", type));

        var json = new byte[length];
        json.AsSpan().Fill((byte)'p');
        json[0] = json[^1] = (byte)'"';

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, type));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.InRange(allocated, 0, 100_000);
    }

    [Theory]
    [InlineData("\\u0070", "p")]
    [InlineData("\\u0283", "\u0283")]
    public void AnEscapedSymbol_IsRead(string json, string expected)
    {
        Assert.Equal(expected, JsonSerializer.Deserialize<SpeechSymbol>($"\"{json}\"").ToString());
    }

    [Theory]
    [InlineData("c\u0327")]
    [InlineData("\\u0063\\u0327")]
    public void TheLongestSound_IsReadHoweverItIsWritten(string symbol)
    {
        var json = $"\"{string.Concat(Enumerable.Repeat(symbol, SpeechSound.MaxLength))}\"";

        Assert.Equal(new string('\u00E7', SpeechSound.MaxLength), JsonSerializer.Deserialize<SpeechSound>(json).ToString());
    }
}

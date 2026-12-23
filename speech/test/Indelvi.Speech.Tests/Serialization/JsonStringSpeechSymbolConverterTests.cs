// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Speech.Serialization;

public sealed class JsonStringSpeechSymbolConverterTests
{
    [Fact]
    public void SymbolsInAnObject_AreStringsAndReadBack()
    {
        const string Json = /*lang=json,strict*/ """{"First":"p","Others":["ʃ"," "],"Missing":null}""";
        Symbols value = new(
            SpeechSymbol.VoicelessBilabialPlosive,
            [SpeechSymbol.VoicelessPostalveolarFricative, SpeechSymbol.WordBreak],
            null);

        var result = JsonSerializer.Deserialize<Symbols>(Json)!;

        Assert.Equal(Json, JsonSerializer.Serialize(value, TestJson.RelaxedEscaping));
        Assert.Equal(value.First, result.First);
        Assert.Equal(value.Others, result.Others);
        Assert.Null(result.Missing);
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"pp\"")]
    [InlineData("\"g\"")]
    [InlineData("\"\\u0000\"")]
    [InlineData("\"\\u0129\"")]
    [InlineData("112")]
    [InlineData("null")]
    [InlineData(/*lang=json,strict*/ """{"Value":"p"}""")]
    public void AValueThatIsNotAStrictSymbol_IsRejected(string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeechSymbol>(json));
    }

    [Theory]
    [InlineData("\\u0070", "p")]
    [InlineData("\\u0283", "\u0283")]
    public void AnEscapedSymbol_IsRead(string json, string expected)
    {
        Assert.Equal(expected, JsonSerializer.Deserialize<SpeechSymbol>($"\"{json}\"").ToString());
    }

    [Fact]
    public void ALongString_IsRejectedWithoutABufferOfItsLength()
    {
        // The first use of the serializer allocates its metadata.
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeechSymbol>("\"pp\""));

        // No other test reads a string of this length. A buffer that one returned to the pool would hide the cost.
        var json = new byte[1 << 21];
        json.AsSpan().Fill((byte)'p');
        json[0] = json[^1] = (byte)'"';

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeechSymbol>(json));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.InRange(allocated, 0, 100_000);
    }

    private sealed record Symbols(SpeechSymbol First, SpeechSymbol[] Others, SpeechSymbol? Missing);
}

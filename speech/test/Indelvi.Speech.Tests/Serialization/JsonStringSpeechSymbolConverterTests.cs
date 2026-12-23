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

    private sealed record Symbols(SpeechSymbol First, SpeechSymbol[] Others, SpeechSymbol? Missing);
}

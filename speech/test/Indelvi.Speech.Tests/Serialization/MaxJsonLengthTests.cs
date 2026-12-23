// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using System.Text.Json;

namespace Indelvi.Speech.Serialization;

/// <summary>
/// JSON holds at most <see cref="SpeechSymbolSequence.MaxJsonLength"/> symbols in a sequence or a transcription.
/// </summary>
public sealed class MaxJsonLengthTests
{
    [Fact]
    public void MaxJsonLength_IsStable()
    {
        // Applications store JSON of up to this length, so a lower limit would refuse it.
        Assert.Equal(16_384, SpeechSymbolSequence.MaxJsonLength);
    }

    // 'c' and a combining cedilla (U+0327) are two characters that become the one symbol 'ç'.
    [Theory]
    [InlineData("a", false)]
    [InlineData("a", true)]
    [InlineData("c\u0327", false)]
    [InlineData("c\u0327", true)]
    public void TheLongestSequence_IsReadAndWritten(string symbol, bool escaped)
    {
        var text = Repeat(symbol, SpeechSymbolSequence.MaxJsonLength);

        var sequence = JsonSerializer.Deserialize<SpeechSymbolSequence>(ToJson(text, escaped));

        Assert.Equal(SpeechSymbolSequence.MaxJsonLength, sequence.Length);
        Assert.Equal(sequence, JsonSerializer.Deserialize<SpeechSymbolSequence>(JsonSerializer.Serialize(sequence)));
    }

    [Theory]
    [InlineData("a", false)]
    [InlineData("a", true)]
    [InlineData("c\u0327", false)]
    [InlineData("c\u0327", true)]
    public void TheLongestTranscription_IsReadAndWritten(string symbol, bool escaped)
    {
        var text = $"/{Repeat(symbol, SpeechSymbolSequence.MaxJsonLength)}/";

        var transcription = JsonSerializer.Deserialize<SpeechTranscription>(ToJson(text, escaped));

        Assert.Equal(TranscriptionNotation.Phonemic, transcription.Notation);
        Assert.Equal(SpeechSymbolSequence.MaxJsonLength, transcription.Symbols.Length);
        Assert.Equal(
            transcription,
            JsonSerializer.Deserialize<SpeechTranscription>(JsonSerializer.Serialize(transcription)));
    }

    [Theory]
    [InlineData("a", false)]
    [InlineData("a", true)]
    [InlineData("c\u0327", false)]
    [InlineData("c\u0327", true)]
    public void OneSymbolTooMany_IsNotRead(string symbol, bool escaped)
    {
        var text = Repeat(symbol, SpeechSymbolSequence.MaxJsonLength + 1);

        AssertNotRead<SpeechSymbolSequence>(ToJson(text, escaped));
        AssertNotRead<SpeechTranscription>(ToJson(text, escaped));
        AssertNotRead<SpeechTranscription>(ToJson($"/{text}/", escaped));
    }

    [Fact]
    public void OneSymbolTooMany_IsNotWritten()
    {
        // Parse has no limit.
        var sequence = SpeechSymbolSequence.ParseInvariant(Repeat("a", SpeechSymbolSequence.MaxJsonLength + 1));
        var transcription = new SpeechTranscription(sequence, TranscriptionNotation.Phonemic);

        _ = Assert.Throws<JsonException>(() => JsonSerializer.Serialize(sequence));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Serialize(transcription));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnOverLongString_IsRefusedWithoutALargeAllocation(bool escaped)
    {
        // A copy of the string would take at least two million bytes.
        var json = Encoding.UTF8.GetBytes(ToJson(Repeat("a", 1_000_000), escaped));

        AssertRefusedWithoutALargeAllocation<SpeechSymbolSequence>(json);
        AssertRefusedWithoutALargeAllocation<SpeechTranscription>(json);
    }

    private static void AssertNotRead<T>(string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<T>(json));
    }

    private static void AssertRefusedWithoutALargeAllocation<T>(byte[] json)
    {
        // The first use of the serializer allocates its metadata.
        _ = JsonSerializer.Deserialize<T>("\"a\""u8);

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<T>(json));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.InRange(allocated, 0, 100_000);
    }

    private static string Repeat(string text, int count)
    {
        return string.Concat(Enumerable.Repeat(text, count));
    }

    private static string ToJson(string text, bool escaped)
    {
        return escaped ? $"\"{string.Concat(text.Select(c => $"\\u{(int)c:X4}"))}\"" : $"\"{text}\"";
    }
}

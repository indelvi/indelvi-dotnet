// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers;
using System.Text;
using System.Text.Json;

namespace Indelvi.Speech.Serialization;

public sealed class JsonStringSpeechSoundConverterTests
{
    /// <summary>
    /// Sounds of <see cref="SpeechSound.MaxLength"/> symbols, and their text.
    /// </summary>
    public static TheoryData<string, string> LongestSounds => new()
    {
        // One character for each symbol, including some that take three bytes in UTF-8.
        { "aaaaaaaa", "aaaaaaaa" },
        { "ⱱⱱⱱⱱ↗↗↗↗", "ⱱⱱⱱⱱ↗↗↗↗" },

        // Four characters that are each split into a letter and a combining tilde.
        { Repeat("\u0129", 4), Repeat("i\u0303", 4) },

        // Sixteen characters, because each 'c' and its combining cedilla (U+0327) become the one symbol 'ç'.
        { Repeat("c\u0327", 8), Repeat("\u00E7", 8) },
    };

    [Theory]
    [MemberData(nameof(LongestSounds))]
    public void Deserialize_WithTheLongestSound_ReadsIt(string text, string expected)
    {
        var sound = JsonSerializer.Deserialize<SpeechSound>($"\"{text}\"");

        Assert.Equal(SpeechSound.MaxLength, sound.Length);
        Assert.Equal(expected, sound.ToString());
    }

    [Theory]
    [MemberData(nameof(LongestSounds))]
    public void Deserialize_WithTheLongestSoundEscaped_ReadsIt(string text, string expected)
    {
        var sound = JsonSerializer.Deserialize<SpeechSound>($"\"{Escape(text)}\"");

        Assert.Equal(SpeechSound.MaxLength, sound.Length);
        Assert.Equal(expected, sound.ToString());
    }

    [Theory]
    [InlineData("a", 9)]
    [InlineData("c\u0327", 9)]
    [InlineData("\u0129", 5)]
    public void Deserialize_WithMoreSymbolsThanASoundHolds_Throws(string text, int count)
    {
        var tooLong = Repeat(text, count);

        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeechSound>($"\"{tooLong}\""));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeechSound>($"\"{Escape(tooLong)}\""));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("\\u0061")]
    public void Deserialize_WithAnOverLongString_ThrowsWithoutALargeAllocation(string character)
    {
        // A copy of the string would take at least two million bytes.
        var json = Encoding.UTF8.GetBytes($"\"{Repeat(character, 1_000_000)}\"");

        AssertThrowsWithoutALargeAllocation(() => JsonSerializer.Deserialize<SpeechSound>(json));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("\\u0061")]
    public void Deserialize_WithAnOverLongStringAcrossTwoBuffers_ThrowsWithoutALargeAllocation(string character)
    {
        var json = Encoding.UTF8.GetBytes($"\"{Repeat(character, 1_000_000)}\"");
        var first = new BufferSegment(json.AsMemory(0, json.Length / 2));
        var last = first.Append(json.AsMemory(json.Length / 2));
        var sequence = new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);

        AssertThrowsWithoutALargeAllocation(() =>
        {
            var reader = new Utf8JsonReader(sequence);
            return JsonSerializer.Deserialize<SpeechSound>(ref reader);
        });
    }

    private static void AssertThrowsWithoutALargeAllocation(Func<SpeechSound> read)
    {
        // The first use of the serializer allocates its metadata.
        Assert.Equal(SpeechSound.OpenFrontUnroundedVowel, JsonSerializer.Deserialize<SpeechSound>("\"a\""u8));

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = Assert.Throws<JsonException>(() => _ = read());
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.InRange(allocated, 0, 100_000);
    }

    private static string Repeat(string text, int count)
    {
        return string.Concat(Enumerable.Repeat(text, count));
    }

    private static string Escape(string text)
    {
        return string.Concat(text.Select(c => $"\\u{(int)c:X4}"));
    }

    private sealed class BufferSegment : ReadOnlySequenceSegment<byte>
    {
        public BufferSegment(ReadOnlyMemory<byte> memory)
        {
            Memory = memory;
        }

        public BufferSegment Append(ReadOnlyMemory<byte> memory)
        {
            var next = new BufferSegment(memory) { RunningIndex = RunningIndex + Memory.Length };
            Next = next;
            return next;
        }
    }
}

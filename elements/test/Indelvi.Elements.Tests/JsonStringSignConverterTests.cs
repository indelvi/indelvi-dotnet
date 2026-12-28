// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using System.Text.Json;
using Indelvi.Elements.Serialization;

namespace Indelvi.Elements;

public sealed class JsonStringSignConverterTests
{
    [Fact]
    public void Serializes_sign_as_json_string()
    {
        var sign = new Sign(SignModality.Spoken, new WordText("run"));
        var json = JsonSerializer.Serialize(sign);
        Assert.Equal("\"spoken:run\"", json);
    }

    [Fact]
    public void Deserializes_sign_from_json_string()
    {
        var sign = JsonSerializer.Deserialize<Sign>("\"written:book\"");
        Assert.Equal(new Sign(SignModality.Written, new WordText("book")), sign);
    }

    [Fact]
    public void Throws_on_malformed_json_string()
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Sign>("\"not-a-sign\""));
    }

    // The longest sign has the longest modality and word. Escaping makes each character six bytes.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Reads_the_longest_sign(bool escaped)
    {
        var word = new string('a', WordText.MaxSerializedCharLength);
        var json = $"\"pictured:{(escaped ? word.Replace("a", """\u0061""", StringComparison.Ordinal) : word)}\"";

        var sign = JsonSerializer.Deserialize<Sign>(json);

        Assert.Equal(new Sign(SignModality.Pictured, new WordText(word)), sign);
        Assert.Equal(sign, JsonSerializer.Deserialize<Sign>(JsonSerializer.Serialize(sign)));
    }

    // The reader must refuse a long string by its length, before it allocates a buffer for the characters.
    [Fact]
    public void Refuses_a_long_string_without_copying_it()
    {
        var json = Encoding.UTF8.GetBytes($"\"spoken:{new string('a', 1_000_000)}\"");
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Sign>("\"\u0061\""u8));

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Sign>(json));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.InRange(allocated, 0, 100_000);
    }

    // Without the limit, the reader copies the string into a pooled buffer. The test above passes if an earlier test
    // left a large enough buffer in the pool, so this one checks the limit itself.
    [Fact]
    public void Reads_no_more_characters_than_the_longest_sign_has()
    {
        Assert.Equal(Sign.MaxSerializedCharLength, new ExposedConverter().Limit);
    }

    [Fact]
    public void Empty_is_stored_as_an_empty_json_string()
    {
        var json = JsonSerializer.Serialize(Sign.Empty);
        Assert.Equal("\"\"", json);
        var actual = JsonSerializer.Deserialize<Sign>(json);
        Assert.Equal(Sign.Empty, actual);
    }

    private sealed class ExposedConverter : JsonStringSignConverter
    {
        public int Limit => MaxCharCountToRead;
    }
}

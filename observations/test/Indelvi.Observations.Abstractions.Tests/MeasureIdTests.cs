// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class MeasureIdTests
{
    [Theory]
    [InlineData((long)MeasureId.MinIdValue)]
    [InlineData(500_000_000_000)]
    [InlineData((long)MeasureId.MaxIdValue)]
    public void ValueInRange_IsAccepted(long value)
    {
        Assert.True(MeasureId.IsValidValue(value));
        Assert.True(MeasureId.IsValidValue((ulong)value));
        Assert.True(MeasureId.TryFromInt64(value, out var id));
        Assert.Equal(value, id.ToInt64());
        Assert.Equal((ulong)value, id.ToUInt64());
        Assert.Equal(id, MeasureId.FromInt64(value));
        Assert.Equal(id, new MeasureId((ulong)value));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData((long)MeasureId.MinIdValue - 1)]
    [InlineData((long)MeasureId.MaxIdValue + 1)]
    public void ValueOutOfRange_IsRejected(long value)
    {
        Assert.False(MeasureId.IsValidValue(value));
        Assert.False(MeasureId.IsValidValue((ulong)value));
        Assert.False(MeasureId.TryFromInt64(value, out _));
        _ = Assert.Throws<ArgumentOutOfRangeException>(nameof(value), () => MeasureId.FromInt64(value));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new MeasureId((ulong)value));
    }

    [Fact]
    public void SerializesToNumber()
    {
        var id = MeasureId.FromInt64(667420532491);
        var json = JsonSerializer.Serialize(id);
        Assert.Equal("667420532491", json);
    }

    [Fact]
    public void JsonRoundtripDictionaryKey()
    {
        var dictionary = new Dictionary<MeasureId, string>
        {
            { MeasureId.GetRandomId(), "TestValue1" },
            { MeasureId.GetRandomId(), "TestValue2" }
        };

        var json = JsonSerializer.Serialize(dictionary);
        var actual = JsonSerializer.Deserialize<Dictionary<MeasureId, string>>(json);

        Assert.NotNull(actual);
        Assert.Equal(2, actual.Count);

        foreach (var kvp in dictionary)
        {
            Assert.True(actual.TryGetValue(kvp.Key, out var value));
            Assert.Equal(kvp.Value, value);
        }
    }

    // The identifiers are those that the Uri overload has always given.
    [Theory]
    [InlineData("https://example.org", 599826225306)]
    [InlineData("https://EXAMPLE.org:443/x", 465925231802)]
    [InlineData(" https://example.org/x ", 465925231802)]
    [InlineData("https://example.org/caf%C3%A9", 930111625202)]
    [InlineData("https://example.org/a%2520b", 613066206774)]
    [InlineData("https://example.org/a%23b", 848404380009)]
    [InlineData("urn:example:Practice", 670919612494)]
    public void FromUri_GivesOneIdForAUriAndItsText(string text, long expected)
    {
        Assert.Equal(expected, MeasureId.FromUri(uri: new Uri(text)).ToInt64());
        Assert.Equal(expected, MeasureId.FromUri(uri: text).ToInt64());
    }

    [Fact]
    public void FromUri_NamesTheNullArgument()
    {
        _ = Assert.Throws<ArgumentNullException>("uri", () => MeasureId.FromUri(uri: default(Uri)!));
    }

    // Unix parses this as a file URI and Windows does not.
    [Fact]
    public void FromUri_TextWithALeadingSlash_IsTheSameOnEveryPlatform()
    {
        Assert.Equal(359953764011, MeasureId.FromUri("/foo").ToInt64());
    }

    // Stored answers refer to measures by these identifiers. A change here needs a migration.
    [Fact]
    public void DerivedIds_KeepTheirPublishedValues()
    {
        Assert.Equal(540188546050, MeasureId.FromUri(new Uri("https://example.org/practice-v1")).ToInt64());
        Assert.Equal(225342227458, MeasureId.FromUri("https://example.org/practice-v2").ToInt64());
        Assert.Equal(882841065320, MeasureId.FromUri("urn:\u00e9").ToInt64());
        Assert.Equal(258292390010, MeasureId.FromUri("").ToInt64());

        // Longer than the stack buffer.
        Assert.Equal(573657870707, MeasureId.FromUri(new string('a', 5000)).ToInt64());
    }
}

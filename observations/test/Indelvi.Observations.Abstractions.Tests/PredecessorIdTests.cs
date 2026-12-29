// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class PredecessorIdTests
{
    [Theory]
    [InlineData((long)PredecessorId.MinIdValue)]
    [InlineData(500_000_000_000)]
    [InlineData((long)PredecessorId.MaxIdValue)]
    public void ValueInRange_IsAccepted(long value)
    {
        Assert.True(PredecessorId.IsValidValue(value));
        Assert.True(PredecessorId.IsValidValue((ulong)value));
        Assert.True(PredecessorId.TryFromInt64(value, out var id));
        Assert.Equal(value, id.ToInt64());
        Assert.Equal((ulong)value, id.ToUInt64());
        Assert.Equal(id, PredecessorId.FromInt64(value));
        Assert.Equal(id, new PredecessorId((ulong)value));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData((long)PredecessorId.MinIdValue - 1)]
    [InlineData((long)PredecessorId.MaxIdValue + 1)]
    public void ValueOutOfRange_IsRejected(long value)
    {
        Assert.False(PredecessorId.IsValidValue(value));
        Assert.False(PredecessorId.IsValidValue((ulong)value));
        Assert.False(PredecessorId.TryFromInt64(value, out _));
        _ = Assert.Throws<ArgumentOutOfRangeException>(nameof(value), () => PredecessorId.FromInt64(value));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new PredecessorId((ulong)value));
    }

    [Fact]
    public void SerializesToNumber()
    {
        var id = PredecessorId.FromInt64(667420532491);
        var json = JsonSerializer.Serialize(id);
        Assert.Equal("667420532491", json);
    }

    [Fact]
    public void JsonRoundtripDictionaryKey()
    {
        var dictionary = new Dictionary<PredecessorId, string>
        {
            { PredecessorId.GetRandomId(), "TestValue1" },
            { PredecessorId.GetRandomId(), "TestValue2" }
        };

        var json = JsonSerializer.Serialize(dictionary);
        var actual = JsonSerializer.Deserialize<Dictionary<PredecessorId, string>>(json);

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
        Assert.Equal(expected, PredecessorId.FromUri(uri: new Uri(text)).ToInt64());
        Assert.Equal(expected, PredecessorId.FromUri(uri: text).ToInt64());
    }

    [Fact]
    public void FromUri_NamesTheNullArgument()
    {
        _ = Assert.Throws<ArgumentNullException>("uri", () => PredecessorId.FromUri(uri: default(Uri)!));
    }

    // Unix parses this as a file URI and Windows does not.
    [Fact]
    public void FromUri_TextWithALeadingSlash_IsTheSameOnEveryPlatform()
    {
        Assert.Equal(359953764011, PredecessorId.FromUri("/foo").ToInt64());
    }

    // Applications store these identifiers. A change here needs a migration.
    [Fact]
    public void DerivedIds_KeepTheirPublishedValuesAndTheLinkDirection()
    {
        var head = new Uri("https://example.org/practice-v1");
        var tail = new Uri("https://example.org/practice-v2");

        Assert.Equal(540188546050, PredecessorId.FromUri(head).ToInt64());
        Assert.Equal(882841065320, PredecessorId.FromUri("urn:\u00e9").ToInt64());
        Assert.Equal(294756365593, PredecessorId.FromMeasures(head, tail).ToInt64());
        Assert.Equal(701667518494, PredecessorId.FromMeasures(tail, head).ToInt64());
        Assert.Equal(
            PredecessorId.FromMeasures(head, tail),
            PredecessorId.FromMeasures(MeasureId.FromUri(head), MeasureId.FromUri(tail)));
    }

    [Fact]
    public void FromMeasures_NamesTheMissingMeasure()
    {
        var uri = new Uri("urn:measure");

        _ = Assert.Throws<ArgumentNullException>("head", () => PredecessorId.FromMeasures(null!, uri));
        _ = Assert.Throws<ArgumentNullException>("tail", () => PredecessorId.FromMeasures(uri, null!));

        var id = MeasureId.FromUri(uri);
        _ = Assert.Throws<ArgumentException>("head", () => PredecessorId.FromMeasures(default, id));
        _ = Assert.Throws<ArgumentException>("tail", () => PredecessorId.FromMeasures(id, default));
    }
}

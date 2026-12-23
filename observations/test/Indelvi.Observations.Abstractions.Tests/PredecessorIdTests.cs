// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class PredecessorIdTests
{
    [Fact]
    public void New_WithValueTooLarge_ShouldThrow()
    {
        // Arrange
        const ulong value = PredecessorId.MaxIdValue + 1;

        // Act
        static void Act()
        {
            _ = new PredecessorId(value);
        }

        // Assert
        _ = Assert.Throws<ArgumentOutOfRangeException>(Act);
    }

    [Fact]
    public void New_WithValueTooSmall_ShouldThrow()
    {
        // Arrange
        const ulong value = PredecessorId.MinIdValue - 1;

        // Act
        static void Act()
        {
            _ = new PredecessorId(value);
        }

        // Assert
        _ = Assert.Throws<ArgumentOutOfRangeException>(Act);
    }

    [Fact]
    public void New_WithValidValue_ShouldCreateNew()
    {
        // Arrange
        const ulong value1 = PredecessorId.MaxIdValue;
        const ulong value2 = PredecessorId.MinIdValue;
        const ulong value3 = PredecessorId.MaxIdValue - ((PredecessorId.MaxIdValue - PredecessorId.MinIdValue) / 2);

        // Act
        var id1 = new PredecessorId(value1);
        var id2 = new PredecessorId(value2);
        var id3 = new PredecessorId(value3);

        // Assert
        Assert.Equal(value1, id1.ToUInt64());
        Assert.Equal(value2, id2.ToUInt64());
        Assert.Equal(value3, id3.ToUInt64());
    }

    [Fact]
    public void IsValidValue_WithValueTooLarge_ShouldReturnFalse()
    {
        // Arrange
        const ulong value = PredecessorId.MaxIdValue + 1;

        // Act
        var isValid = PredecessorId.IsValidValue(value);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValidValue_WithValueTooSmall_ShouldReturnFalse()
    {
        // Arrange
        const ulong value = PredecessorId.MinIdValue - 1;

        // Act
        var isValid = PredecessorId.IsValidValue(value);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValidValue_WithValidValues_ShouldReturnTrue()
    {
        // Arrange
        const ulong value1 = PredecessorId.MaxIdValue;
        const ulong value2 = PredecessorId.MinIdValue;
        const ulong value3 = PredecessorId.MaxIdValue - ((PredecessorId.MaxIdValue - PredecessorId.MinIdValue) / 2);

        // Act
        var isValid1 = PredecessorId.IsValidValue(value1);
        var isValid2 = PredecessorId.IsValidValue(value2);
        var isValid3 = PredecessorId.IsValidValue(value3);

        // Assert
        Assert.True(isValid1);
        Assert.True(isValid2);
        Assert.True(isValid3);
    }

    [Fact]
    public void IsValidValue_WithValidValues_Long_ShouldReturnTrue()
    {
        // Arrange
        const long value1 = (long)PredecessorId.MaxIdValue;
        const long value2 = (long)PredecessorId.MinIdValue;
        const long value3 = (long)(PredecessorId.MaxIdValue - ((PredecessorId.MaxIdValue - PredecessorId.MinIdValue) / 2));

        // Act
        var isValid1 = PredecessorId.IsValidValue(value1);
        var isValid2 = PredecessorId.IsValidValue(value2);
        var isValid3 = PredecessorId.IsValidValue(value3);

        // Assert
        Assert.True(isValid1);
        Assert.True(isValid2);
        Assert.True(isValid3);
    }

    [Fact]
    public void TryFromInt64_WithInvalidValue_ShouldReturnFalse()
    {
        // Arrange
        const long value = (long)(PredecessorId.MaxIdValue + 1);

        // Act
        var result = PredecessorId.TryFromInt64(value, out _);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void TryFromInt64_WithValidValue_ShouldReturnTrueAndValue()
    {
        // Arrange
        const long value = (long)PredecessorId.MaxIdValue;

        // Act
        var result = PredecessorId.TryFromInt64(value, out var id);

        // Assert
        Assert.True(result);
        Assert.Equal((ulong)value, id.ToUInt64());
    }

    [Fact]
    public void FromInt64_WithInvalidValue_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        const long value = (long)(PredecessorId.MinIdValue - 1);

        // Act
        static void Act()
        {
            _ = PredecessorId.FromInt64(value);
        }

        // Assert
        _ = Assert.Throws<ArgumentOutOfRangeException>(Act);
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
    public void FromUri_GivesOneIdForAUriAndItsText(string uri, long expected)
    {
        Assert.Equal(expected, PredecessorId.FromUri(new Uri(uri)).ToInt64());
        Assert.Equal(expected, PredecessorId.FromUri(uri).ToInt64());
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

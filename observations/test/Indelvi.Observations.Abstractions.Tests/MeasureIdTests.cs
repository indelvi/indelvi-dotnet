// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class MeasureIdTests
{
    [Fact]
    public void New_WithValueTooLarge_ShouldThrow()
    {
        // Arrange
        const ulong value = MeasureId.MaxIdValue + 1;

        // Act
        static void Act()
        {
            _ = new MeasureId(value);
        }

        // Assert
        _ = Assert.Throws<ArgumentOutOfRangeException>(Act);
    }

    [Fact]
    public void New_WithValueTooSmall_ShouldThrow()
    {
        // Arrange
        const ulong value = MeasureId.MinIdValue - 1;

        // Act
        static void Act()
        {
            _ = new MeasureId(value);
        }

        // Assert
        _ = Assert.Throws<ArgumentOutOfRangeException>(Act);
    }

    [Fact]
    public void New_WithValidValue_ShouldCreateNew()
    {
        // Arrange
        const ulong value1 = MeasureId.MaxIdValue;
        const ulong value2 = MeasureId.MinIdValue;
        const ulong value3 = MeasureId.MaxIdValue - ((MeasureId.MaxIdValue - MeasureId.MinIdValue) / 2);

        // Act
        var id1 = new MeasureId(value1);
        var id2 = new MeasureId(value2);
        var id3 = new MeasureId(value3);

        // Assert
        Assert.Equal(value1, id1.ToUInt64());
        Assert.Equal(value2, id2.ToUInt64());
        Assert.Equal(value3, id3.ToUInt64());
    }

    [Fact]
    public void IsValidValue_WithValueTooLarge_ShouldReturnFalse()
    {
        // Arrange
        const ulong value = MeasureId.MaxIdValue + 1;

        // Act
        var isValid = MeasureId.IsValidValue(value);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValidValue_WithValueTooSmall_ShouldReturnFalse()
    {
        // Arrange
        const ulong value = MeasureId.MinIdValue - 1;

        // Act
        var isValid = MeasureId.IsValidValue(value);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public void IsValidValue_WithValidValues_ShouldReturnTrue()
    {
        // Arrange
        const ulong value1 = MeasureId.MaxIdValue;
        const ulong value2 = MeasureId.MinIdValue;
        const ulong value3 = MeasureId.MaxIdValue - ((MeasureId.MaxIdValue - MeasureId.MinIdValue) / 2);

        // Act
        var isValid1 = MeasureId.IsValidValue(value1);
        var isValid2 = MeasureId.IsValidValue(value2);
        var isValid3 = MeasureId.IsValidValue(value3);

        // Assert
        Assert.True(isValid1);
        Assert.True(isValid2);
        Assert.True(isValid3);
    }

    [Fact]
    public void IsValidValue_WithValidValues_Long_ShouldReturnTrue()
    {
        // Arrange
        const long value1 = (long)MeasureId.MaxIdValue;
        const long value2 = (long)MeasureId.MinIdValue;
        const long value3 = (long)(MeasureId.MaxIdValue - ((MeasureId.MaxIdValue - MeasureId.MinIdValue) / 2));

        // Act
        var isValid1 = MeasureId.IsValidValue(value1);
        var isValid2 = MeasureId.IsValidValue(value2);
        var isValid3 = MeasureId.IsValidValue(value3);

        // Assert
        Assert.True(isValid1);
        Assert.True(isValid2);
        Assert.True(isValid3);
    }

    [Fact]
    public void TryFromInt64_WithInvalidValue_ShouldReturnFalse()
    {
        // Arrange
        const long value = (long)(MeasureId.MaxIdValue + 1);

        // Act
        var result = MeasureId.TryFromInt64(value, out _);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void TryFromInt64_WithValidValue_ShouldReturnTrueAndValue()
    {
        // Arrange
        const long value = (long)MeasureId.MaxIdValue;

        // Act
        var result = MeasureId.TryFromInt64(value, out var id);

        // Assert
        Assert.True(result);
        Assert.Equal((ulong)value, id.ToUInt64());
    }

    [Fact]
    public void FromInt64_WithInvalidValue_ShouldThrowArgumentOutOfRangeException()
    {
        // Arrange
        const long value = (long)(MeasureId.MinIdValue - 1);

        // Act
        static void Act()
        {
            _ = MeasureId.FromInt64(value);
        }

        // Assert
        _ = Assert.Throws<ArgumentOutOfRangeException>(Act);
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
    public void FromUri_GivesOneIdForAUriAndItsText(string uri, long expected)
    {
        Assert.Equal(expected, MeasureId.FromUri(new Uri(uri)).ToInt64());
        Assert.Equal(expected, MeasureId.FromUri(uri).ToInt64());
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

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Language;

public class SignTests
{
    [Theory]
    [InlineData("spoken", "ball", "spoken:ball")]
    [InlineData("written", "ball", "written:ball")]
    [InlineData("gestured", "ball", "gestured:ball")]
    [InlineData("pictured", "ball", "pictured:ball")]
    public void ToStringReturnsExpected(string modalityValue, string wordValue, string expected)
    {
        var modality = SignModality.Parse(modalityValue, CultureInfo.InvariantCulture);
        var word = WordText.Parse(wordValue, CultureInfo.InvariantCulture);
        var sign = new Sign(modality, word);
        Assert.Equal(expected, sign.ToString());
    }

    [Theory]
    [InlineData("spoken:ball")]
    [InlineData("written:ball")]
    [InlineData("gestured:ball")]
    [InlineData("pictured:ball")]
    public void SerializeDeserialize(string signValue)
    {
        var sign = Sign.Parse(signValue, CultureInfo.InvariantCulture);
        AssertJson.Roundtrip(sign);
    }

    [Fact]
    public void TryFormat_WhenDestinationTooSmall_ReturnsFalseAndResetsCharsWritten()
    {
        var sign = Sign.Parse("spoken:ball", CultureInfo.InvariantCulture);
        Span<char> destination = stackalloc char["spoken:".Length];

        var result = sign.TryFormat(destination, out var charsWritten);

        Assert.False(result);
        Assert.Equal(0, charsWritten);
    }

    [Fact]
    public void Empty_ToStringAndTryParse_RoundTripsEmptyString()
    {
        Assert.Equal(string.Empty, Sign.Empty.ToString());
        Assert.True(Sign.TryParse(string.Empty, CultureInfo.InvariantCulture, out var parsed));
        Assert.Equal(Sign.Empty, parsed);
        Assert.False(Sign.TryParse(null, CultureInfo.InvariantCulture, out _));
    }

    // The input can be long or private, so the message leaves it out.
    [Theory]
    [InlineData("ball")]
    [InlineData(":ball")]
    [InlineData("spoken:")]
    [InlineData("signed:ball")]
    [InlineData("spoken:ball:bat")]
    public void Parse_OfAnInvalidSign_ThrowsWithoutTheInput(string value)
    {
        Assert.False(Sign.TryParse(value, CultureInfo.InvariantCulture, out var sign));
        Assert.Equal(default, sign);

        var fromString = Assert.Throws<FormatException>(() => Sign.Parse(value, CultureInfo.InvariantCulture));
        var fromSpan = Assert.Throws<FormatException>(() => Sign.Parse(value.AsSpan(), null));

        Assert.DoesNotContain(value, fromString.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(value, fromSpan.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_WithMixedDefaultAndNonDefault_ThrowsArgumentException()
    {
        _ = Assert.Throws<ArgumentException>(() => new Sign(SignModality.Spoken, default));
        _ = Assert.Throws<ArgumentException>(() => new Sign(default, new WordText("ball")));
    }

    [Fact]
    public void PartiallyInitializedViaInit_TryFormatReturnsFalse_AndToStringThrowsInvalidOperationException()
    {
        var modalityOnly = new Sign { Modality = SignModality.Spoken };
        var wordCleared = new Sign(SignModality.Spoken, new WordText("ball")) with { Word = default };
        var modalityCleared = new Sign(SignModality.Spoken, new WordText("ball")) with { Modality = default };
        Span<char> buffer = stackalloc char[64];

        foreach (var partial in new[] { modalityOnly, wordCleared, modalityCleared })
        {
            Assert.False(partial.TryFormat(buffer, out var charsWritten));
            Assert.Equal(0, charsWritten);
            _ = Assert.Throws<InvalidOperationException>(partial.ToString);
        }
    }
}

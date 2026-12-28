// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Elements;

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
    // An accent as a separate character, Hindi, Thai, and a letter beyond U+FFFF.
    [InlineData("spoken:cafe\u0301")]
    [InlineData("spoken:\u0939\u093F\u0928\u094D\u0926\u0940")]
    [InlineData("spoken:\u0E17\u0E35\u0E48")]
    [InlineData("spoken:\U00020BB7")]
    public void SerializeDeserialize(string signValue)
    {
        var sign = Sign.Parse(signValue, CultureInfo.InvariantCulture);
        Assert.Equal(signValue, sign.ToString());
        AssertJson.Roundtrip(sign);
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
    public void TryParse_AcceptsTheLongestWordInEveryModality()
    {
        var word = new WordText(new string('a', WordText.MaxSerializedCharLength));
        foreach (var modality in SignModality.All)
        {
            var text = $"{modality}:{word}";
            Assert.True(Sign.TryParse(text, out var sign));
            Assert.Equal(new Sign(modality, word), sign);
            Assert.False(Sign.TryParse(text + "a", out _));
        }
    }

    [Fact]
    public void TryParse_RefusesOversizedInputWithOrWithoutASeparator()
    {
        var input = new string('a', Sign.MaxSerializedCharLength + 1);
        Assert.False(Sign.TryParse(input.AsSpan(), out var sign));
        Assert.Equal(default, sign);
        Assert.False(Sign.TryParse($"spoken:{input}", out sign));
        Assert.Equal(default, sign);
    }

    [Fact]
    public void Constructor_WithMixedDefaultAndNonDefault_ThrowsArgumentException()
    {
        _ = Assert.Throws<ArgumentException>(() => new Sign(SignModality.Spoken, default));
        _ = Assert.Throws<ArgumentException>(() => new Sign(default, new WordText("ball")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("spoken:ball")]
    public void EverySign_CanBeInterpolated(string value)
    {
        var sign = Sign.Parse(value, CultureInfo.InvariantCulture);

        Assert.Equal($"[{value}]", string.Create(CultureInfo.InvariantCulture, $"[{sign}]"));
        Assert.Equal($"[{value}]", string.Create(CultureInfo.InvariantCulture, $"[{sign:G}]"));
    }

    // A setter would allow a sign with only one of its parts. TryFormat could never write it, and interpolation asks
    // for a larger buffer for as long as TryFormat returns false.
    [Theory]
    [InlineData(nameof(Sign.Modality))]
    [InlineData(nameof(Sign.Word))]
    public void Parts_CannotBeSetSeparately(string property)
    {
        Assert.False(typeof(Sign).GetProperty(property)!.CanWrite);
    }

    [Theory]
    [InlineData("G")]
    [InlineData("g")]
    public void GeneralFormatPreservesTheModalityAndWord(string format)
    {
        const string text = "spoken:Cat";
        var sign = Sign.Parse(text, CultureInfo.InvariantCulture);
        Assert.Equal(text, sign.ToString(format, CultureInfo.InvariantCulture));

        Span<char> buffer = stackalloc char[text.Length];
        Assert.False(sign.TryFormat(buffer[..^1], out var none, format, CultureInfo.InvariantCulture));
        Assert.Equal(0, none);
        Assert.True(sign.TryFormat(buffer, out var written, format, CultureInfo.InvariantCulture));
        Assert.Equal(text, buffer[..written].ToString());
    }

    [Fact]
    public void TryFormat_NeedsRoomForTheWholeSign()
    {
        const string text = "spoken:ball";
        var sign = Sign.Parse(text, CultureInfo.InvariantCulture);
        Span<char> buffer = stackalloc char[text.Length];

        for (var length = 0; length < text.Length; length++)
        {
            Assert.False(sign.TryFormat(buffer[..length], out var none));
            Assert.Equal(0, none);
        }

        Assert.True(sign.TryFormat(buffer, out var charsWritten));
        Assert.Equal(text, buffer[..charsWritten].ToString());
    }
}

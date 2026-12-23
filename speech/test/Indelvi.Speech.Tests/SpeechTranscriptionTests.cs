// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

public sealed class SpeechTranscriptionTests
{
    [Theory]
    [InlineData("/kloʊz/")]
    [InlineData("/kloʊs/")]
    [InlineData("/ˈɛərəpleɪn/")]
    [InlineData("/prəˈvaɪd/")]
    [InlineData("/ˈzaɪləfoʊn/")]
    [InlineData("/ˈzɛbrə/")]
    [InlineData("/ʃɛər/")]
    [InlineData("/tʃɛər/")]
    public void CanCreateAndFormat(string example)
    {
        var original = SpeechTranscription.Parse(example, CultureInfo.InvariantCulture);
        var formatted = original.ToString();
        Assert.Equal(example, formatted);
    }

    [Fact]
    public void TryFormat_WithLargerBuffer_ShouldWriteClosingDelimiterWithinCharsWritten()
    {
        var transcription = SpeechTranscription.Parse("/a/", CultureInfo.InvariantCulture);
        Span<char> buffer = stackalloc char[8];

        var success = transcription.TryFormat(buffer, out var charsWritten, default, default);

        Assert.True(success);
        Assert.Equal(3, charsWritten);
        Assert.Equal("/a/", buffer[..charsWritten].ToString());
    }

    [Theory]
    [InlineData("k\u00E6t")]
    [InlineData("/k\u00E6t/")]
    public void TryFormat_WithAShortBuffer_WritesNothing(string text)
    {
        var transcription = SpeechTranscription.Parse(text, CultureInfo.InvariantCulture);
        var buffer = new char[transcription.ToString().Length - 1];

        Assert.False(transcription.TryFormat(buffer, out var charsWritten, default, null));
        Assert.Equal(0, charsWritten);
        Assert.All(buffer, c => Assert.Equal('\0', c));
    }

    [Theory]
    [InlineData("[]", true, TranscriptionNotation.Phonetic)]
    [InlineData("/x-ray/", true, TranscriptionNotation.Phonemic)]
    [InlineData("[a/", false, TranscriptionNotation.Undefined)]
    [InlineData("/", false, TranscriptionNotation.Undefined)]
    [InlineData("a", false, TranscriptionNotation.Undefined)]
    [InlineData("", false, TranscriptionNotation.Undefined)]
    public void TryGetNotation_ChecksOnlyTheDelimiters(string text, bool found, TranscriptionNotation expected)
    {
        Assert.Equal(found, SpeechTranscription.TryGetNotation(text, out var notation));
        Assert.Equal(expected, notation);
    }

    [Theory]
    [InlineData("kloʊz/")]
    [InlineData("/kloʊs")]
    [InlineData("/x-ray/")]
    [InlineData("[prəˈvaɪd")]
    public void InvalidTranscriptionsThrowOnParse(string example)
    {
        _ = Assert.Throws<FormatException>(() => SpeechTranscription.Parse(example, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("\u0129", TranscriptionNotation.Undefined)]
    [InlineData("[\u0129]", TranscriptionNotation.Phonetic)]
    public void ASinglePrecomposedLetterIsSplit(string text, TranscriptionNotation notation)
    {
        var transcription = SpeechTranscription.Parse(text, CultureInfo.InvariantCulture);

        Assert.Equal(notation, transcription.Notation);
        Assert.Equal("i\u0303", transcription.Symbols.ToString());
    }

    [Theory]
    [InlineData("/")]
    [InlineData("[")]
    [InlineData("g")]
    public void ASingleCharacterThatIsNotIpaIsRejected(string text)
    {
        Assert.False(SpeechTranscription.TryParse(text, CultureInfo.InvariantCulture, out _));
    }

    [Theory]
    [InlineData((TranscriptionNotation)(-1))]
    [InlineData((TranscriptionNotation)6)]
    public void AnUndefinedNotationIsRejected(TranscriptionNotation notation)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(
            () => new SpeechTranscription(SpeechSymbol.VoicelessVelarPlosive, notation));
        _ = Assert.Throws<ArgumentOutOfRangeException>(
            () => new SpeechTranscription(SpeechSymbolSequence.ParseInvariant("k\u00E6t"), notation));
    }

    [Theory]
    [MemberData(nameof(WordTranscriptions))]
    public void CanCreateWordTranscriptions(string example)
    {
        var original = SpeechTranscription.Parse(example, CultureInfo.InvariantCulture);
        var formatted = original.ToString();
        Assert.Equal(example, formatted);
    }

    public static TheoryData<string> WordTranscriptions => TranscriptionData.PhoneticWords;
}

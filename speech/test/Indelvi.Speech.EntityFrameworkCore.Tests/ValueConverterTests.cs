// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Speech.EntityFrameworkCore.Tests;

/// <summary>
/// Applications store the text that these converters write, so it may not change.
/// </summary>
public sealed class ValueConverterTests
{
    [Theory]
    [InlineData("p")]
    [InlineData("e\u026A")]
    [InlineData("t\u0361\u0283")]
    public void ASound_IsStoredAsItsText(string text)
    {
        var sound = SpeechSound.ParseInvariant(text);

        Assert.Equal(text, SpeechSoundToStringConverter.Default.ConvertToProvider(sound));
        Assert.Equal(sound, SpeechSoundToStringConverter.Default.ConvertFromProvider(text));
    }

    [Theory]
    [InlineData("k\u00E6t", TranscriptionNotation.Undefined)]
    [InlineData("[k\u02B0\u00E6t]", TranscriptionNotation.Phonetic)]
    [InlineData("/\u02C8k\u026At\u0259n/", TranscriptionNotation.Phonemic)]
    public void ATranscription_IsStoredWithItsDelimiters(string text, TranscriptionNotation notation)
    {
        var transcription = SpeechTranscription.Parse(text, CultureInfo.InvariantCulture);

        Assert.Equal(notation, transcription.Notation);
        Assert.Equal(text, SpeechTranscriptionToStringConverter.Default.ConvertToProvider(transcription));
        Assert.Equal(transcription, SpeechTranscriptionToStringConverter.Default.ConvertFromProvider(text));
    }

    [Fact]
    public void AList_IsStoredAsAJsonArrayWithoutEscapes()
    {
        SpeechTranscription[] transcriptions =
        [
            SpeechTranscription.Parse("/\u02C8k\u026At\u0259n/", CultureInfo.InvariantCulture),
            SpeechTranscription.Parse("[t\u0361\u0283]", CultureInfo.InvariantCulture)
        ];
        const string json = "[\"/\u02C8k\u026At\u0259n/\",\"[t\u0361\u0283]\"]";

        Assert.Equal(json, SpeechTranscriptionListToJsonStringConverter.ConvertTo(transcriptions));
        Assert.Equal(transcriptions, SpeechTranscriptionListToJsonStringConverter.ConvertFrom(json));
    }

    [Fact]
    public void AStoredList_CanHaveEscapesAndCanBeChanged()
    {
        var transcriptions = SpeechTranscriptionListToJsonStringConverter.ConvertFrom("""["/k\u00E6t/"]""");
        transcriptions.Add(SpeechTranscription.Parse("/k\u00E6ts/", CultureInfo.InvariantCulture));

        Assert.Equal(["/k\u00E6t/", "/k\u00E6ts/"], transcriptions.Select(value => value.ToString()));
    }

    [Fact]
    public void AnEmptyList_IsStoredAsAnEmptyArray()
    {
        Assert.Equal("[]", SpeechTranscriptionListToJsonStringConverter.ConvertTo([]));
        Assert.Empty(SpeechTranscriptionListToJsonStringConverter.ConvertFrom("[]"));
    }

    [Fact]
    public void InvalidText_IsRejected()
    {
        // The keyboard letter g is not a phonetic symbol.
        _ = Assert.Throws<InvalidOperationException>(() => SpeechSoundToStringConverter.ConvertFrom("g"));
        _ = Assert.Throws<InvalidOperationException>(() => SpeechTranscriptionToStringConverter.ConvertFrom("/g/"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[\"/g/\"]")]
    [InlineData("[\"/k/\"")]
    public void InvalidLists_AreRejected(string json)
    {
        _ = Assert.Throws<InvalidOperationException>(() => SpeechTranscriptionListToJsonStringConverter.ConvertFrom(json));
    }

    [Fact]
    public void AListOfTheLongestTranscription_IsStoredAndRead()
    {
        var text = $"/{new string('a', SpeechSymbolSequence.MaxJsonLength)}/";
        SpeechTranscription[] transcriptions = [SpeechTranscription.Parse(text, CultureInfo.InvariantCulture)];

        var json = SpeechTranscriptionListToJsonStringConverter.ConvertTo(transcriptions);

        Assert.Equal(transcriptions, SpeechTranscriptionListToJsonStringConverter.ConvertFrom(json));
    }

    [Fact]
    public void ATranscriptionLongerThanJsonAllows_IsStoredAsTextButNotInAList()
    {
        var text = $"/{new string('a', SpeechSymbolSequence.MaxJsonLength + 1)}/";
        var transcription = SpeechTranscription.Parse(text, CultureInfo.InvariantCulture);

        Assert.Equal(text, SpeechTranscriptionToStringConverter.ConvertTo(transcription));
        Assert.Equal(transcription, SpeechTranscriptionToStringConverter.ConvertFrom(text));

        _ = Assert.Throws<JsonException>(() => SpeechTranscriptionListToJsonStringConverter.ConvertTo([transcription]));
        _ = Assert.Throws<InvalidOperationException>(
            () => SpeechTranscriptionListToJsonStringConverter.ConvertFrom($"[\"{text}\"]"));
    }
}

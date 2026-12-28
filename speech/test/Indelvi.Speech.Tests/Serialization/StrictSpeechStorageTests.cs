// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Speech.Serialization;

public sealed class StrictSpeechStorageTests
{
    private static readonly JsonSerializerOptions s_strict = new()
    {
        Converters =
        {
            JsonStringSpeechSymbolConverter.Strict,
            JsonStringSpeechSoundConverter.Strict,
            JsonStringSpeechSymbolSequenceConverter.Strict,
            JsonStringSpeechTranscriptionConverter.Strict
        }
    };

    [Fact]
    public void EmptySymbolsAndSoundsCannotBeReadBack()
    {
        Assert.False(SpeechStorage.CanRoundTripText(default(SpeechSymbol)));
        Assert.False(SpeechStorage.CanRoundTripJson(default(SpeechSymbol)));
        Assert.False(SpeechStorage.CanRoundTripText(SpeechSound.Empty));
        Assert.False(SpeechStorage.CanRoundTripJson(SpeechSound.Empty));
        AssertStrictWriteFails(default(SpeechSymbol));
        AssertStrictWriteFails(SpeechSound.Empty);

        AssertSameJson(default(SpeechSymbolSequence));
        AssertSameJson(SpeechTranscription.Empty);
    }

    [Fact]
    public void AnAlternativeSymbolCannotBeWrittenEvenInsideAnotherValue()
    {
        var symbol = SpeechSymbol.VoicedVelarPlosiveAlt;
        SpeechSound sound = symbol;
        SpeechSymbolSequence sequence = [SpeechSymbol.WordBreak, symbol];
        var transcription = new SpeechTranscription(sequence, TranscriptionNotation.Phonetic);

        AssertStrictWriteFails(symbol);
        AssertStrictWriteFails(sound);
        AssertStrictWriteFails(sequence);
        AssertStrictWriteFails(transcription);
        AssertStrictWriteFails(new[] { SpeechTranscription.Empty, transcription });
    }

    [Theory]
    [InlineData(" ")]
    [InlineData(" k")]
    [InlineData("k ")]
    [InlineData(" k ")]
    public void WordBreaksAtTheEdgesRequireDelimiters(string text)
    {
        var symbols = SpeechSymbolSequence.ParseInvariant(text);
        var plain = new SpeechTranscription(symbols, TranscriptionNotation.Undefined);
        var delimited = new SpeechTranscription(symbols, TranscriptionNotation.Phonetic);

        Assert.True(SpeechStorage.CanRoundTripText(symbols));
        Assert.False(SpeechStorage.CanRoundTripText(plain));
        Assert.False(SpeechStorage.CanRoundTripJson(plain));
        Assert.True(SpeechStorage.CanRoundTripJson(delimited));

        AssertSameJson(symbols);
        AssertSameJson(delimited);
        AssertStrictWriteFails(plain);

        // The same reader still accepts and trims the original JSON.
        var json = JsonSerializer.Serialize(plain);
        Assert.Equal(SpeechTranscription.Parse(text, null), JsonSerializer.Deserialize<SpeechTranscription>(json, s_strict));
    }

    [Fact]
    public void StrictWritesPreserveExistingEncodings()
    {
        AssertSameJson(SpeechSymbol.WordBreak);
        AssertSameJson(SpeechSound.ParseInvariant(" "));
        AssertSameJson(SpeechSound.VoicedPostalveolarAffricate);
        AssertSameJson(SpeechTranscription.Parse("k æ", null));
        AssertSameJson(Phonemes.English.p);
        Assert.Equal(SpeechTranscription.Parse("/k/", null),
            JsonSerializer.Deserialize<SpeechTranscription>("\" /k/ \"", s_strict));
    }

    [Fact]
    public void OnlyJsonLimitsTheNumberOfSymbols()
    {
        var symbols = SpeechSymbolSequence.ParseInvariant(new string('k', SpeechSymbolSequence.MaxJsonLength + 1));
        var transcription = new SpeechTranscription(symbols, TranscriptionNotation.Phonetic);

        Assert.True(SpeechStorage.CanRoundTripText(symbols));
        Assert.True(SpeechStorage.CanRoundTripText(transcription));
        Assert.False(SpeechStorage.CanRoundTripJson(symbols));
        Assert.False(SpeechStorage.CanRoundTripJson(transcription));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Serialize(symbols, s_strict));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Serialize(transcription, s_strict));
        AssertSameJson(symbols[..^1]);
    }

    private static void AssertStrictWriteFails<T>(T value)
    {
        // The default writer still permits these values.
        _ = JsonSerializer.Serialize(value);
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Serialize(value, s_strict));
    }

    private static void AssertSameJson<T>(T value)
    {
        var json = JsonSerializer.Serialize(value, s_strict);
        Assert.Equal(JsonSerializer.Serialize(value), json);
        Assert.Equal(value, JsonSerializer.Deserialize<T>(json, s_strict));
    }
}

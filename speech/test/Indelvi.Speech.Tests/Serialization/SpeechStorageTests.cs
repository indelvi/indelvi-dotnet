// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Speech.Serialization;

public sealed class SpeechStorageTests
{
    [Fact]
    public void EmptySymbolsAndSoundsCannotBeWritten()
    {
        Assert.False(SpeechStorage.CanRoundTripText(default(SpeechSymbol)));
        Assert.False(SpeechStorage.CanRoundTripJson(default(SpeechSymbol)));
        Assert.False(SpeechStorage.CanRoundTripText(SpeechSound.Empty));
        Assert.False(SpeechStorage.CanRoundTripJson(SpeechSound.Empty));
        AssertWriteFails(default(SpeechSymbol));
        AssertWriteFails(SpeechSound.Empty);

        AssertRoundTrip(default(SpeechSymbolSequence));
        AssertRoundTrip(SpeechTranscription.Empty);
        Assert.Null(JsonSerializer.Deserialize<SpeechSound?>(JsonSerializer.Serialize<SpeechSound?>(null)));
    }

    [Fact]
    public void JsonKeysFollowTheSameRulesAsValues()
    {
        var alternative = SpeechSymbol.VoicedVelarPlosiveAlt;
        var plain = new SpeechTranscription(SpeechSymbolSequence.ParseInvariant(" k "), TranscriptionNotation.Undefined);
        AssertKeyRejected(default(SpeechSymbol));
        AssertKeyRejected(alternative);
        AssertKeyRejected(SpeechSound.Empty);
        AssertKeyRejected(SpeechSound.FromSymbol(alternative));
        AssertKeyRejected<SpeechSymbolSequence>([alternative]);
        AssertKeyRejected(plain);
        AssertKeyRoundTrips(SpeechSymbol.WordBreak);
        AssertKeyRoundTrips(SpeechSound.VoicelessVelarPlosive);
        AssertKeyRoundTrips(plain.Symbols);
        AssertKeyRoundTrips(new SpeechTranscription(plain.Symbols, TranscriptionNotation.Phonetic));
    }

    private static void AssertKeyRejected<T>(T key) where T : struct
    {
        var values = new Dictionary<T, int> { [key] = 1 };
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Serialize(values));
    }

    private static void AssertKeyRoundTrips<T>(T key) where T : struct
    {
        var values = new Dictionary<T, int> { [key] = 1 };
        var json = JsonSerializer.Serialize(values);
        var restored = JsonSerializer.Deserialize<Dictionary<T, int>>(json);
        Assert.NotNull(restored);
        Assert.Equal(key, Assert.Single(restored).Key);
    }

    [Fact]
    public void DefaultSymbolsInASequenceCannotBeWritten()
    {
        SpeechSymbolSequence symbols = [SpeechSymbol.VoicelessVelarPlosive, default];
        Assert.False(SpeechStorage.CanRoundTripJson(symbols));
        AssertWriteFails(symbols);
        AssertWriteFails(new SpeechTranscription(symbols, TranscriptionNotation.Phonetic));
    }

    [Fact]
    public void AnAlternativeSymbolCannotBeWrittenEvenInsideAnotherValue()
    {
        var symbol = SpeechSymbol.VoicedVelarPlosiveAlt;
        var sound = SpeechSound.FromSymbol(symbol);
        SpeechSymbolSequence sequence = [SpeechSymbol.WordBreak, symbol];
        var transcription = new SpeechTranscription(sequence, TranscriptionNotation.Phonetic);

        AssertWriteFails(symbol);
        AssertWriteFails(sound);
        AssertWriteFails(sequence);
        AssertWriteFails(transcription);
        AssertWriteFails(new[] { SpeechTranscription.Empty, transcription });
        AssertWriteFails(new Phoneme { Language = Phonemes.English.g.Language, Abstraction = sound });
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

        AssertRoundTrip(symbols);
        AssertRoundTrip(delimited);
        AssertWriteFails(plain);

        // The same reader still accepts and trims the original JSON.
        var json = JsonSerializer.Serialize(text);
        Assert.Equal(SpeechTranscription.Parse(text, null), JsonSerializer.Deserialize<SpeechTranscription>(json));
    }

    [Fact]
    public void WordBreaksInSymbolsSoundsAndBetweenLettersRoundTrip()
    {
        AssertRoundTrip(SpeechSymbol.WordBreak);
        AssertRoundTrip(SpeechSound.ParseInvariant(" "));
        AssertRoundTrip(SpeechTranscription.Parse("k æ", null));
        Assert.Equal(SpeechTranscription.Parse("/k/", null),
            JsonSerializer.Deserialize<SpeechTranscription>("\" /k/ \""));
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
        AssertWriteFails(symbols);
        AssertWriteFails(transcription);
        AssertRoundTrip(symbols[..^1]);
    }

    private static void AssertWriteFails<T>(T value)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Serialize(value));
    }

    private static void AssertRoundTrip<T>(T value)
    {
        Assert.Equal(value, JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value)));
    }
}

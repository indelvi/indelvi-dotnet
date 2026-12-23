// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using System.Text.Json;

namespace Indelvi.Speech;

/// <summary>
/// Applications store the text and JSON of these types, so neither may change.
/// </summary>
public sealed class StoredFormatTests
{
    // The strict IPA symbols in code point order.
    private const string StrictSymbols =
        " .abcdefhijklmnopqrstuvwxyz|\u00E6\u00E7\u00F0\u00F8\u0127\u014B\u0153\u01C0\u01C1\u01C2\u01C3" +
        "\u0250\u0251\u0252\u0253\u0254\u0255\u0256\u0257\u0258\u0259\u025B\u025C\u025E\u025F\u0260\u0261" +
        "\u0262\u0263\u0264\u0265\u0266\u0267\u0268\u026A\u026C\u026D\u026E\u026F\u0270\u0271\u0272\u0273" +
        "\u0274\u0275\u0276\u0278\u0279\u027A\u027B\u027D\u027E\u0280\u0281\u0282\u0283\u0284\u0288\u0289" +
        "\u028A\u028B\u028C\u028D\u028E\u028F\u0290\u0291\u0292\u0294\u0295\u0298\u0299\u029B\u029C\u029D" +
        "\u029F\u02A1\u02A2\u02B0\u02B2\u02B7\u02BC\u02C8\u02CC\u02D0\u02D1\u02DE\u02E0\u02E1\u02E4\u02E5" +
        "\u02E6\u02E7\u02E8\u02E9\u0303\u0306\u0308\u0318\u0319\u031A\u031C\u031D\u031E\u031F\u0320\u0324" +
        "\u0325\u0329\u032A\u032C\u032F\u0330\u0334\u0339\u033A\u033B\u033C\u033D\u0361\u03B2\u03B8\u03C7" +
        "\u2016\u203F\u207F\u2191\u2193\u2197\u2198\u2C71\uA71B\uA71C";

    [Fact]
    public void StrictIpa_HasTheSameSymbols()
    {
        Assert.Equal(StrictSymbols, string.Concat(SpeechSymbol.StrictIpa.Order().Select(symbol => (char)symbol)));
    }

    [Fact]
    public void EverySymbol_WritesItsCharacter()
    {
        foreach (var c in StrictSymbols)
        {
            var text = c.ToString();
            var symbol = new SpeechSymbol(c);
            var sequence = SpeechSymbolSequence.ParseInvariant(text);
            var sound = SpeechSound.ParseInvariant(text);

            Assert.Equal(text, symbol.ToString());
            Assert.Equal(text, sequence.ToString());
            Assert.Equal(text, sound.ToString());

            var json = char.IsAscii(c) ? $"\"{c}\"" : $"\"\\u{(int)c:X4}\"";

            Assert.Equal(json, JsonSerializer.Serialize(symbol));
            Assert.Equal(json, JsonSerializer.Serialize(sequence));
            Assert.Equal(json, JsonSerializer.Serialize(sound));

            Assert.Equal(symbol, JsonSerializer.Deserialize<SpeechSymbol>(json));
            Assert.Equal(sequence, JsonSerializer.Deserialize<SpeechSymbolSequence>(json));
            Assert.Equal(sound, JsonSerializer.Deserialize<SpeechSound>(json));
        }
    }

    [Theory]
    [InlineData(TranscriptionNotation.Undefined, "kæt")]
    [InlineData(TranscriptionNotation.Phonetic, "[kæt]")]
    [InlineData(TranscriptionNotation.Phonemic, "/kæt/")]
    [InlineData(TranscriptionNotation.Prosodic, "{kæt}")]
    [InlineData(TranscriptionNotation.IndistinguishableOrSilentArticulation, "(kæt)")]
    [InlineData(TranscriptionNotation.ObscuredSpeechOrObscuringNoise, "⸨kæt⸩")]
    public void EveryNotation_WritesItsDelimiters(TranscriptionNotation notation, string text)
    {
        var transcription = new SpeechTranscription(SpeechSymbolSequence.ParseInvariant("kæt"), notation);

        Assert.Equal(text, transcription.ToString());
        Assert.Equal(transcription, SpeechTranscription.Parse(text, CultureInfo.InvariantCulture));

        var json = JsonSerializer.Serialize(transcription, TestJson.RelaxedEscaping);

        Assert.Equal($"\"{text}\"", json);
        Assert.Equal(transcription, JsonSerializer.Deserialize<SpeechTranscription>(json));
    }

    [Fact]
    public void Phoneme_WritesItsLanguageAbstractionAndAllophones()
    {
        const string Json = """{"language":"en","abstraction":"p","allophones":["pʰ"]}""";

        Assert.Equal(Json, JsonSerializer.Serialize(Phonemes.English.p, TestJson.RelaxedEscaping));
        Assert.Equal(Phonemes.English.p, JsonSerializer.Deserialize<Phoneme>(Json));
    }

    [Fact]
    public void SpeechSound_WritesUtf8()
    {
        Span<byte> buffer = stackalloc byte[16];

        Assert.True(SpeechSound.VoicedPostalveolarAffricate.TryFormat(buffer, out var bytesWritten, default, null));
        Assert.Equal("d͡ʒ", Encoding.UTF8.GetString(buffer[..bytesWritten]));
    }
}

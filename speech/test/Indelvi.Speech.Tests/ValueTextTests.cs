// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

public sealed class ValueTextTests
{
    [Fact]
    public void ProviderFreeOverloadsRoundTripValues()
    {
        AssertValueText.RoundTripText(SpeechSound.ParseInvariant("æ"));
        AssertValueText.RoundTripText(SpeechSymbolSequence.ParseInvariant("kæt"));
        AssertValueText.RoundTripText(SpeechTranscription.Parse("[kæt]", CultureInfo.InvariantCulture));
        AssertValueText.RoundTrip(SpeechSymbol.OpenBackRounded, SpeechSymbol.Parse, SpeechSymbol.Parse,
            SpeechSymbol.TryParse, SpeechSymbol.OpenBackRounded.TryFormat);
    }

    [Fact]
    public void ParsingSoundsAndTranscriptionsAcceptsTextOrSpans()
    {
#pragma warning disable CA1305 // These tests exercise the provider-free overloads, including null literal dispatch.
        var sound = SpeechSound.Parse("k");
        Assert.Equal(sound, SpeechSound.Parse("k".AsSpan()));
        Assert.True(SpeechSound.TryParse("k", out var fromString));
        Assert.True(SpeechSound.TryParse("k".AsSpan(), out var fromSpan));
        Assert.Equal(sound, fromString);
        Assert.Equal(sound, fromSpan);
        Assert.False(SpeechSound.TryParse(null, out _));
        _ = Assert.Throws<ArgumentNullException>("s", () => SpeechSound.Parse(null!));

        var transcription = SpeechTranscription.Parse("/k/");
        Assert.Equal(transcription, SpeechTranscription.Parse("/k/".AsSpan()));
        Assert.True(SpeechTranscription.TryParse("/k/", out var parsed));
        Assert.True(SpeechTranscription.TryParse("/k/".AsSpan(), out var parsedSpan));
        Assert.Equal(transcription, parsed);
        Assert.Equal(transcription, parsedSpan);
        Assert.False(SpeechTranscription.TryParse(null, out _));
        _ = Assert.Throws<ArgumentNullException>("s", () => SpeechTranscription.Parse(null!));
#pragma warning restore CA1305
    }

    [Fact]
    public void DefaultFormattingUsesTheExistingSpeechRepresentations()
    {
        var sound = SpeechSound.ParseInvariant("æ");
        var symbols = SpeechSymbolSequence.ParseInvariant("æ");
        var transcription = SpeechTranscription.Parse("[æ]", CultureInfo.InvariantCulture);
        Span<char> chars = stackalloc char[3];
        Span<byte> bytes = stackalloc byte[2];

        Assert.True(sound.TryFormat(chars, out var written));
        Assert.Equal("æ", chars[..written].ToString());
        Assert.True(sound.TryFormat(bytes, out written));
        Assert.True(bytes[..written].SequenceEqual("æ"u8));
        Assert.True(symbols.TryFormat(chars, out written));
        Assert.Equal("æ", chars[..written].ToString());
        Assert.True(symbols.TryFormat(bytes, out written));
        Assert.True(bytes[..written].SequenceEqual("æ"u8));
        Assert.False(transcription.TryFormat(chars[..2], out written));
        Assert.Equal(0, written);
        Assert.True(transcription.TryFormat(chars, out written));
        Assert.Equal("[æ]", chars[..written].ToString());
    }
}

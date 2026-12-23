// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

/// <summary>
/// The text that a <c>Parse</c> method refuses can be long or private, so its exception must not repeat it.
/// </summary>
public sealed class ParseMessageTests
{
    private const string InvalidText = "private#text";

    [Fact]
    public void SpeechSymbol_LeavesTheTextOutOfTheMessage()
    {
        AssertLeavesTextOut(() => SpeechSymbol.Parse(InvalidText, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void SpeechSymbolSequence_LeavesTheTextOutOfTheMessage()
    {
        AssertLeavesTextOut(() => SpeechSymbolSequence.Parse(InvalidText, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void SpeechSound_LeavesTheTextOutOfTheMessage()
    {
        AssertLeavesTextOut(() => SpeechSound.Parse(InvalidText, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void SpeechTranscription_LeavesTheTextOutOfTheMessage()
    {
        AssertLeavesTextOut(() => SpeechTranscription.Parse(InvalidText, CultureInfo.InvariantCulture));
    }

    private static void AssertLeavesTextOut<T>(Func<T> parse)
    {
        var exception = Assert.Throws<FormatException>(() => _ = parse());

        Assert.DoesNotContain(InvalidText, exception.ToString(), StringComparison.Ordinal);
    }
}

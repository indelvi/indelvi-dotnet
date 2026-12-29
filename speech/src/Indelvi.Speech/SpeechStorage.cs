// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

/// <summary>
/// Checks whether the standard speech text and JSON formats preserve a value when read back.
/// </summary>
/// <remarks>
/// These checks inspect the symbols without formatting or parsing them. They do not account for
/// database column limits or custom serializers.
/// </remarks>
public static class SpeechStorage
{
    /// <summary>
    /// Determines whether the symbol has a strict IPA encoding that the text parser accepts.
    /// </summary>
    public static bool CanRoundTripText(SpeechSymbol value)
    {
        return SpeechSymbol.IsStrictIpaSymbol(value.Value);
    }

    /// <summary>
    /// Determines whether the sound is nonempty and consists of strict IPA symbols.
    /// </summary>
    public static bool CanRoundTripText(SpeechSound value)
    {
        return !value.IsEmpty && SpeechSymbol.AllStrictIpa(value.AsCharSpan());
    }

    /// <summary>
    /// Determines whether the sequence consists of strict IPA symbols. An empty sequence is allowed.
    /// </summary>
    public static bool CanRoundTripText(SpeechSymbolSequence value)
    {
        return SpeechSymbol.AllStrictIpa(value.AsCharSpan());
    }

    /// <summary>
    /// Determines whether the transcription contains only strict IPA symbols and retains all its word breaks.
    /// </summary>
    /// <remarks>Parsing trims spaces outside the delimiters. Without delimiters this removes any initial
    /// or final word breaks.</remarks>
    public static bool CanRoundTripText(SpeechTranscription value)
    {
        var symbols = value.Symbols;
        return CanRoundTripText(symbols)
            && (value.Notation != TranscriptionNotation.Undefined
                || symbols.IsEmpty
                || (symbols[0] != SpeechSymbol.WordBreak && symbols[^1] != SpeechSymbol.WordBreak));
    }

    /// <summary>
    /// Determines whether the symbol can be written to JSON and read back unchanged.
    /// </summary>
    public static bool CanRoundTripJson(SpeechSymbol value)
    {
        return CanRoundTripText(value);
    }

    /// <summary>
    /// Determines whether the sound can be written to JSON and read back unchanged.
    /// </summary>
    public static bool CanRoundTripJson(SpeechSound value)
    {
        return CanRoundTripText(value);
    }

    /// <summary>
    /// Determines whether the sequence can be read back unchanged and fits within
    /// <see cref="SpeechSymbolSequence.MaxJsonLength"/>.
    /// </summary>
    public static bool CanRoundTripJson(SpeechSymbolSequence value)
    {
        return value.Length <= SpeechSymbolSequence.MaxJsonLength && CanRoundTripText(value);
    }

    /// <summary>
    /// Determines whether the transcription can be read back unchanged and its symbols fit within
    /// <see cref="SpeechSymbolSequence.MaxJsonLength"/>.
    /// </summary>
    public static bool CanRoundTripJson(SpeechTranscription value)
    {
        return value.Symbols.Length <= SpeechSymbolSequence.MaxJsonLength && CanRoundTripText(value);
    }
}

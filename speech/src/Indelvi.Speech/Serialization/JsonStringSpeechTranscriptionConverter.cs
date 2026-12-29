// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Axiotypic.Text.Json.Serialization;

namespace Indelvi.Speech.Serialization;

/// <summary>
/// A <see cref="System.Text.Json.Serialization.JsonConverter"/> that serializes
/// <see cref="SpeechTranscription"/> values as JSON strings.
/// </summary>
/// <remarks>
/// A value of more than <see cref="SpeechSymbolSequence.MaxJsonLength"/> symbols is not read or written.
/// </remarks>
public class JsonStringSpeechTranscriptionConverter : SpanParsableCharWritingJsonConverter<SpeechTranscription>
{
    /// <summary>
    /// The default <see cref="JsonStringSpeechTranscriptionConverter"/> instance.
    /// </summary>
    public static readonly JsonStringSpeechTranscriptionConverter Default = new();

    /// <summary>
    /// Gets the maximum number of characters to read: two for each of the
    /// <see cref="SpeechSymbolSequence.MaxJsonLength"/> symbols and two for the delimiters. A longer string is
    /// refused, and the limit also bounds the buffer.
    /// </summary>
    /// <remarks>
    /// The symbol <c>ç</c> can be written as two characters, <c>c</c> and a combining cedilla (U+0327). Any
    /// whitespace around the transcription is ignored, but it counts toward this limit.
    /// </remarks>
    protected override int MaxCharCountToRead => (2 * SpeechSymbolSequence.MaxJsonLength) + 2;

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(SpeechTranscription value)
    {
        // The base converter calls this for both ordinary values and dictionary keys.
        if (!SpeechStorage.CanRoundTripJson(value))
        {
            throw new JsonException(value.Symbols.Length > SpeechSymbolSequence.MaxJsonLength
                ? $"The transcription has more than {SpeechSymbolSequence.MaxJsonLength} symbols."
                : "The transcription contains a symbol outside strict IPA or would lose an initial or final word break.");
        }

        return value.CharCount;
    }

    /// <inheritdoc/>
    protected override bool TryParse(ReadOnlySpan<char> data, [MaybeNullWhen(false)] out SpeechTranscription value)
    {
        return base.TryParse(data, out value) && value.Symbols.Length <= SpeechSymbolSequence.MaxJsonLength;
    }

    /// <inheritdoc/>
    /// <exception cref="JsonException"><paramref name="value"/> has a symbol outside strict IPA,
    /// has more than <see cref="SpeechSymbolSequence.MaxJsonLength"/> symbols, or would lose
    /// an initial or final word break when read back.</exception>
    public override void Write(Utf8JsonWriter writer, SpeechTranscription value, JsonSerializerOptions options)
    {
        base.Write(writer, value, options);
    }
}

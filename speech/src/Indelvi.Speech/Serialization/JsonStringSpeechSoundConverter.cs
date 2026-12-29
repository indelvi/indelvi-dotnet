// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Text.Json.Serialization;

namespace Indelvi.Speech.Serialization;

/// <summary>
/// A <see cref="System.Text.Json.Serialization.JsonConverter"/> that serializes
/// <see cref="SpeechSound"/> values as JSON strings.
/// </summary>
public class JsonStringSpeechSoundConverter : SpanParsableCharWritingJsonConverter<SpeechSound>
{
    /// <summary>
    /// The default <see cref="JsonStringSpeechSoundConverter"/> instance.
    /// </summary>
    public static readonly JsonStringSpeechSoundConverter Default = new();

    /// <summary>
    /// Gets the maximum number of characters to read: two for each of the <see cref="SpeechSound.MaxLength"/>
    /// symbols. A longer string is refused, and the limit also bounds the buffer.
    /// </summary>
    /// <remarks>
    /// The symbol <c>ç</c> can be written as two characters, <c>c</c> and a combining cedilla (U+0327). Every
    /// other character that is read gives at least one symbol.
    /// </remarks>
    protected override int MaxCharCountToRead => SpeechSound.MaxCharCountToParse;

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(SpeechSound value)
    {
        // The base converter calls this for both ordinary values and dictionary keys.
        if (!SpeechStorage.CanRoundTripJson(value))
        {
            throw new JsonException("The sound is empty or contains a symbol outside strict IPA.");
        }

        return value.Length;
    }
}

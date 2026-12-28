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
    /// Gets a converter that reads the same JSON as <see cref="Default"/> and throws <see cref="JsonException"/>
    /// before writing a value that <see cref="SpeechStorage.CanRoundTripJson(SpeechSound)"/> rejects.
    /// </summary>
    public static JsonStringSpeechSoundConverter Strict { get; } = new StrictConverter();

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
        return value.Length;
    }

    private sealed class StrictConverter : JsonStringSpeechSoundConverter
    {
        public override void Write(Utf8JsonWriter writer, SpeechSound value, JsonSerializerOptions options)
        {
            if (!SpeechStorage.CanRoundTripJson(value))
            {
                throw new JsonException("Cannot write a SpeechSound that would not read back unchanged.");
            }

            base.Write(writer, value, options);
        }
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Text.Json.Serialization;

namespace Indelvi.Speech.Serialization;

/// <summary>
/// A <see cref="System.Text.Json.Serialization.JsonConverter"/> that serializes
/// <see cref="SpeechSymbol"/> values as JSON strings.
/// </summary>
public class JsonStringSpeechSymbolConverter : SpanParsableCharWritingJsonConverter<SpeechSymbol>
{
    /// <summary>
    /// The default <see cref="JsonStringSpeechSymbolConverter"/> instance.
    /// </summary>
    public static readonly JsonStringSpeechSymbolConverter Default = new();

    /// <summary>
    /// Gets a converter that reads the same JSON as <see cref="Default"/> and throws <see cref="JsonException"/>
    /// before writing a value that <see cref="SpeechStorage.CanRoundTripJson(SpeechSymbol)"/> rejects.
    /// </summary>
    public static JsonStringSpeechSymbolConverter Strict { get; } = new StrictConverter();

    /// <inheritdoc/>
    protected override int MaxCharCountToRead => SpeechSymbol.MaxSerializedCharLength;

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(SpeechSymbol value)
    {
        return SpeechSymbol.MaxSerializedCharLength;
    }

    private sealed class StrictConverter : JsonStringSpeechSymbolConverter
    {
        public override void Write(Utf8JsonWriter writer, SpeechSymbol value, JsonSerializerOptions options)
        {
            if (!SpeechStorage.CanRoundTripJson(value))
            {
                throw new JsonException("Cannot write a SpeechSymbol that would not read back unchanged.");
            }

            base.Write(writer, value, options);
        }
    }
}

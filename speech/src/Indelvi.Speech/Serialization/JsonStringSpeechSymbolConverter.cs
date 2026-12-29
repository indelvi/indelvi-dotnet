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

    /// <inheritdoc/>
    protected override int MaxCharCountToRead => SpeechSymbol.MaxSerializedCharLength;

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(SpeechSymbol value)
    {
        // The base converter calls this for both ordinary values and dictionary keys.
        if (!SpeechStorage.CanRoundTripJson(value))
        {
            throw new JsonException("The symbol is uninitialized or outside strict IPA.");
        }

        return SpeechSymbol.MaxSerializedCharLength;
    }
}

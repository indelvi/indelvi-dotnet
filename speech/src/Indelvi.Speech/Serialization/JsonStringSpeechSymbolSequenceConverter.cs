// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Primitives.Text.Json.Serialization;

namespace Indelvi.Speech.Serialization;

/// <summary>
/// A <see cref="System.Text.Json.Serialization.JsonConverter"/> that serializes
/// <see cref="SpeechSymbolSequence"/> values as JSON strings.
/// </summary>
public class JsonStringSpeechSymbolSequenceConverter : SpanParsableCharWritingJsonConverter<SpeechSymbolSequence>
{
    /// <summary>
    /// The default <see cref="JsonStringSpeechSymbolSequenceConverter"/> instance.
    /// </summary>
    public static readonly JsonStringSpeechSymbolSequenceConverter Default = new();

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(SpeechSymbolSequence value)
    {
        return value.Length;
    }
}

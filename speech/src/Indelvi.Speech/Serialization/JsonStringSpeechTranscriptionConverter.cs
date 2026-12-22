// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Primitives;
using Axiotypic.Values.Primitives.Text.Json.Serialization;

namespace Indelvi.Speech.Serialization;

/// <summary>
/// A <see cref="System.Text.Json.Serialization.JsonConverter"/> that serializes
/// <see cref="SpeechTranscription"/> values as JSON strings.
/// </summary>
public class JsonStringSpeechTranscriptionConverter : SpanParsableCharWritingJsonConverter<SpeechTranscription>
{
    /// <summary>
    /// The default <see cref="JsonStringSpeechTranscriptionConverter"/> instance.
    /// </summary>
    public static readonly JsonStringSpeechTranscriptionConverter Default = new();

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(SpeechTranscription value)
    {
        return ((ISpanFormattableCharCountProvider)value).GetCharCount(null, null);
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Primitives.Text.Json.Serialization;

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

    /// <inheritdoc/>
    protected override int MaxCharCountToRead => SpeechSound.MaxCharCountToParse;

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(SpeechSound value)
    {
        return value.Length;
    }
}

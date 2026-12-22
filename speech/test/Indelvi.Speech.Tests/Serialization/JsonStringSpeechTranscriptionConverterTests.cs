// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Speech.Serialization;

public sealed class JsonStringSpeechTranscriptionConverterTests
{
    [Theory]
    [MemberData(nameof(WordTranscriptions))]
    public void SerializeDeserialize(string transcription)
    {
        var json = $"\"{transcription}\"";
        var deserialized = JsonSerializer.Deserialize<SpeechTranscription>(json, TestJson.RelaxedEscaping);
        Assert.NotEqual(default, deserialized);

        var serialized = JsonSerializer.Serialize(deserialized, TestJson.RelaxedEscaping);
        Assert.Equal(json, serialized);

        var original = SpeechTranscription.Parse(transcription, CultureInfo.InvariantCulture);
        Assert.Equal(original, deserialized);
    }

    [Fact]
    public void Deserialize_WithPrecomposedNfcCharacter_WritesTheDecomposedForm()
    {
        // U+0129 is 'i' with a tilde in one character. It is stored as 'i' and the combining tilde U+0303.
        var deserialized = JsonSerializer.Deserialize<SpeechTranscription>("\"[s\u0129]\"", TestJson.RelaxedEscaping);

        Assert.Equal(SpeechTranscription.Parse("[si\u0303]", CultureInfo.InvariantCulture), deserialized);
        Assert.Equal("\"[si\u0303]\"", JsonSerializer.Serialize(deserialized, TestJson.RelaxedEscaping));
    }

    public static TheoryData<string> WordTranscriptions => TranscriptionData.PhoneticWords;
}

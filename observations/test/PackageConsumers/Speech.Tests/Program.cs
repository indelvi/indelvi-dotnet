// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Indelvi.Observations;
using Indelvi.Speech;

if (JsonSerializer.IsReflectionEnabledByDefault)
{
    throw new InvalidOperationException("Expected generated JSON metadata.");
}

var transcription = SpeechTranscription.Parse("/ˈkɪtən/", CultureInfo.InvariantCulture);
var initial = transcription.Symbols.GetInitialSound();
if (transcription.Notation != TranscriptionNotation.Phonemic ||
    initial != SpeechSound.VoicelessVelarPlosive ||
    !Phonemes.English.k.IsMatch(initial) ||
    !transcription.Symbols.Equals("kɪtən", SpeechSymbolSequenceComparison.ConsonantsAndVowels))
{
    throw new InvalidOperationException("The transcription was read incorrectly.");
}

var sound = SpeechSound.VoicelessPostalveolarAffricate;
const string archive = """["\u0061\u026A","t\u0361\u0283"]""";
var sounds = JsonSerializer.Deserialize(archive, SpeechContext.Default.SpeechSoundArray);
if (sounds is not [_, var affricate] || affricate != sound ||
    JsonSerializer.Serialize(sounds, SpeechContext.Default.SpeechSoundArray) != """["a\u026A","t\u0361\u0283"]""")
{
    throw new InvalidOperationException("The stored sounds did not round-trip.");
}

var json = JsonSerializer.Serialize(transcription, SpeechContext.Default.SpeechTranscription);
if (JsonSerializer.Deserialize(json, SpeechContext.Default.SpeechTranscription) != transcription)
{
    throw new InvalidOperationException("The transcription did not round-trip.");
}

foreach (var phoneme in Phonemes.English.All)
{
    var text = JsonSerializer.Serialize(phoneme, SpeechContext.Default.Phoneme);
    if (JsonSerializer.Deserialize(text, SpeechContext.Default.Phoneme) != phoneme)
    {
        throw new InvalidOperationException($"The phoneme {phoneme} did not round-trip.");
    }
}

IObservationParameter parameter = sound;
if (parameter.ParameterType != MeasurementParameterType.Text || !parameter.GetTextId().SequenceEqual("t͡ʃ"))
{
    throw new InvalidOperationException("The sound has the wrong parameter identifier.");
}

[JsonSerializable(typeof(Phoneme))]
[JsonSerializable(typeof(SpeechSound[]))]
[JsonSerializable(typeof(SpeechTranscription))]
internal sealed partial class SpeechContext : JsonSerializerContext;

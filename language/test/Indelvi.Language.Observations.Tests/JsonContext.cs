// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Observations;
using Indelvi.Speech;

namespace Indelvi.Language;

[JsonSerializable(typeof(IObservation))]
[JsonSerializable(typeof(Measure<Amount>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency, ChecklistItemId>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency, SentenceId>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency, SpeechSound>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency, WordId>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency>))]
[JsonSerializable(typeof(Measure<Binary, ChecklistItemId>))]
[JsonSerializable(typeof(Measure<Binary, SentenceId>))]
[JsonSerializable(typeof(Measure<Binary, SpeechSound>))]
[JsonSerializable(typeof(Measure<Binary, WordId>))]
[JsonSerializable(typeof(Measure<Binary>))]
[JsonSerializable(typeof(Measure<Completeness, ChecklistItemId>))]
[JsonSerializable(typeof(Measure<Completeness, SentenceId>))]
[JsonSerializable(typeof(Measure<Completeness, SpeechSound>))]
[JsonSerializable(typeof(Measure<Completeness, WordId>))]
[JsonSerializable(typeof(Measure<Completeness>))]
[JsonSerializable(typeof(Measure<Count>))]
[JsonSerializable(typeof(Measure<SignedRatio>))]
[JsonSerializable(typeof(Measure<SpeechClarity, ChecklistItemId>))]
[JsonSerializable(typeof(Measure<SpeechClarity, SentenceId>))]
[JsonSerializable(typeof(Measure<SpeechClarity, SpeechSound>))]
[JsonSerializable(typeof(Measure<SpeechClarity, WordId>))]
[JsonSerializable(typeof(Measure<SpeechClarity>))]
[JsonSerializable(typeof(Observation))]
[JsonSerializable(typeof(Observation<Amount>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency, ChecklistItemId>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency, SentenceId>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency, SpeechSound>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency, WordId>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency>))]
[JsonSerializable(typeof(Observation<Binary, ChecklistItemId>))]
[JsonSerializable(typeof(Observation<Binary, SentenceId>))]
[JsonSerializable(typeof(Observation<Binary, SpeechSound>))]
[JsonSerializable(typeof(Observation<Binary, WordId>))]
[JsonSerializable(typeof(Observation<Binary>))]
[JsonSerializable(typeof(Observation<Completeness, ChecklistItemId>))]
[JsonSerializable(typeof(Observation<Completeness, SentenceId>))]
[JsonSerializable(typeof(Observation<Completeness, SpeechSound>))]
[JsonSerializable(typeof(Observation<Completeness, WordId>))]
[JsonSerializable(typeof(Observation<Completeness>))]
[JsonSerializable(typeof(Observation<Count>))]
[JsonSerializable(typeof(Observation<SpeechClarity, ChecklistItemId>))]
[JsonSerializable(typeof(Observation<SpeechClarity, SentenceId>))]
[JsonSerializable(typeof(Observation<SpeechClarity, SpeechSound>))]
[JsonSerializable(typeof(Observation<SpeechClarity, WordId>))]
[JsonSerializable(typeof(Observation<SpeechClarity>))]
internal sealed partial class JsonContext : JsonSerializerContext;

/// <summary>
/// The test context with the language shapes added, as an application configures its own context. Shapes with a
/// parameter read and write as an <see cref="Observation"/> only through it.
/// </summary>
internal static class LanguageJson
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        TypeInfoResolver = LanguageObservationShapes.AddTo(JsonContext.Default),
    };

    public static JsonTypeInfo<Observation> Observation { get; } = Options.GetTypeInfo<Observation>();
}

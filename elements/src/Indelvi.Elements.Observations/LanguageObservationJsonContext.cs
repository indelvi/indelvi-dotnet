// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json.Serialization;
using Indelvi.Observations;
using Indelvi.Speech;

namespace Indelvi.Elements;

/// <summary>
/// Source-generated JSON metadata for the measure and observation types of
/// <see cref="LanguageObservationShapes"/>.
/// </summary>
[JsonSerializable(typeof(Measure<Binary, SpeechSound>))]
[JsonSerializable(typeof(Measure<Binary, WordId>))]
[JsonSerializable(typeof(Measure<Binary, SentenceId>))]
[JsonSerializable(typeof(Measure<Binary, ChecklistItemId>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency, SpeechSound>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency, WordId>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency, SentenceId>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency, ChecklistItemId>))]
[JsonSerializable(typeof(Measure<SpeechClarity, SpeechSound>))]
[JsonSerializable(typeof(Measure<SpeechClarity, WordId>))]
[JsonSerializable(typeof(Measure<SpeechClarity, SentenceId>))]
[JsonSerializable(typeof(Measure<SpeechClarity, ChecklistItemId>))]
[JsonSerializable(typeof(Measure<Completeness, SpeechSound>))]
[JsonSerializable(typeof(Measure<Completeness, WordId>))]
[JsonSerializable(typeof(Measure<Completeness, SentenceId>))]
[JsonSerializable(typeof(Measure<Completeness, ChecklistItemId>))]
[JsonSerializable(typeof(Observation<Binary, SpeechSound>))]
[JsonSerializable(typeof(Observation<Binary, WordId>))]
[JsonSerializable(typeof(Observation<Binary, SentenceId>))]
[JsonSerializable(typeof(Observation<Binary, ChecklistItemId>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency, SpeechSound>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency, WordId>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency, SentenceId>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency, ChecklistItemId>))]
[JsonSerializable(typeof(Observation<SpeechClarity, SpeechSound>))]
[JsonSerializable(typeof(Observation<SpeechClarity, WordId>))]
[JsonSerializable(typeof(Observation<SpeechClarity, SentenceId>))]
[JsonSerializable(typeof(Observation<SpeechClarity, ChecklistItemId>))]
[JsonSerializable(typeof(Observation<Completeness, SpeechSound>))]
[JsonSerializable(typeof(Observation<Completeness, WordId>))]
[JsonSerializable(typeof(Observation<Completeness, SentenceId>))]
[JsonSerializable(typeof(Observation<Completeness, ChecklistItemId>))]
internal sealed partial class LanguageObservationJsonContext : JsonSerializerContext;

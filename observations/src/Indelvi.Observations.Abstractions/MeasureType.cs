// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// Identifies types of observations.
/// </summary>
/// <remarks>
/// <para>
/// The named values are the full set. Each names the type of value that its observations carry and, for a
/// parameterized type, the kind of item that the parameter identifies. Stored JSON holds the number, so a
/// value keeps its number in every release. Indelvi names a new value in a minor release.
/// </para>
/// <para>
/// A number without a name is not a measure type. <c>ObservationShape.Create</c> in the
/// <c>Indelvi.Observations</c> package rejects one, and a measure or observation of a value type that no
/// named value carries fails when it is created.
/// </para>
/// </remarks>
[JsonConverter(typeof(JsonStringEnumConverter<MeasureType>))]
public enum MeasureType
{
    /// <summary>
    /// An unknown or unspecified measure type.
    /// </summary>
    [JsonStringEnumMemberName("unknown")]
    Unknown,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue}"/> with a <see cref="Observations.Binary"/> value.
    /// </summary>
    [JsonStringEnumMemberName("binary")]
    Binary = 101,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.Binary"/> value
    /// and a speech sound parameter.
    /// </summary>
    [JsonStringEnumMemberName("binary_speech_sound")]
    BinarySpeechSound = 111,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.Binary"/> value
    /// and a word identifier.
    /// </summary>
    [JsonStringEnumMemberName("binary_word")]
    BinaryWord = 112,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.Binary"/> value
    /// and a sentence identifier.
    /// </summary>
    [JsonStringEnumMemberName("binary_sentence")]
    BinarySentence = 113,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.Binary"/> value
    /// and a checklist item identifier.
    /// </summary>
    [JsonStringEnumMemberName("binary_checklist_item")]
    BinaryChecklistItem = 114,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue}"/> with a <see cref="Observations.BehaviorFrequency"/> value.
    /// </summary>
    [JsonStringEnumMemberName("behavior_frequency")]
    BehaviorFrequency = 1001,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.BehaviorFrequency"/> value
    /// and a speech sound parameter.
    /// </summary>
    [JsonStringEnumMemberName("behavior_frequency_speech_sound")]
    BehaviorFrequencySpeechSound = 1011,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.BehaviorFrequency"/> value
    /// and a word identifier.
    /// </summary>
    [JsonStringEnumMemberName("behavior_frequency_word")]
    BehaviorFrequencyWord = 1012,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.BehaviorFrequency"/> value
    /// and a sentence identifier.
    /// </summary>
    [JsonStringEnumMemberName("behavior_frequency_sentence")]
    BehaviorFrequencySentence = 1013,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.BehaviorFrequency"/> value
    /// and a checklist item identifier.
    /// </summary>
    [JsonStringEnumMemberName("behavior_frequency_checklist_item")]
    BehaviorFrequencyChecklistItem = 1014,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue}"/> with a <see cref="Observations.Count"/> value.
    /// </summary>
    [JsonStringEnumMemberName("count")]
    Count = 2001,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue}"/> with an <see cref="Observations.Amount"/> value.
    /// </summary>
    [JsonStringEnumMemberName("amount")]
    Amount = 2010,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue}"/> with a <see cref="Observations.SpeechClarity"/> value.
    /// </summary>
    [JsonStringEnumMemberName("speech_clarity")]
    SpeechClarity = 3001,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.SpeechClarity"/> value
    /// and a speech sound parameter.
    /// </summary>
    [JsonStringEnumMemberName("speech_clarity_speech_sound")]
    SpeechClaritySpeechSound = 3011,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.SpeechClarity"/> value
    /// and a word identifier.
    /// </summary>
    [JsonStringEnumMemberName("speech_clarity_word")]
    SpeechClarityWord = 3012,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.SpeechClarity"/> value
    /// and a sentence identifier.
    /// </summary>
    [JsonStringEnumMemberName("speech_clarity_sentence")]
    SpeechClaritySentence = 3013,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.SpeechClarity"/> value
    /// and a checklist item identifier.
    /// </summary>
    [JsonStringEnumMemberName("speech_clarity_checklist_item")]
    SpeechClarityChecklistItem = 3014,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue}"/> with a <see cref="Observations.Completeness"/> value.
    /// </summary>
    [JsonStringEnumMemberName("completeness")]
    Completeness = 4001,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.Completeness"/> value
    /// and a speech sound parameter.
    /// </summary>
    [JsonStringEnumMemberName("completeness_speech_sound")]
    CompletenessSpeechSound = 4011,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.Completeness"/> value
    /// and a word identifier.
    /// </summary>
    [JsonStringEnumMemberName("completeness_word")]
    CompletenessWord = 4012,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.Completeness"/> value
    /// and a sentence identifier.
    /// </summary>
    [JsonStringEnumMemberName("completeness_sentence")]
    CompletenessSentence = 4013,

    /// <summary>
    /// Gets the type id for an <see cref="IObservation{TValue, TParam}"/> with a <see cref="Observations.Completeness"/> value
    /// and a checklist item identifier.
    /// </summary>
    [JsonStringEnumMemberName("completeness_checklist_item")]
    CompletenessChecklistItem = 4014,
}

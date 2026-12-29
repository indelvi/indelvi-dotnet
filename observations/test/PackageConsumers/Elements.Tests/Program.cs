// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Axiotypic.Globalization;
using Indelvi.Elements;
using Indelvi.Observations;
using Indelvi.Speech;

if (JsonSerializer.IsReflectionEnabledByDefault)
{
    throw new InvalidOperationException("Expected generated JSON metadata.");
}

ValueJsonTests.Run();

// Stored data holds these identifiers and numbers, so they must not change.
var word = new WordText("run").GetId(new WordMeaningId(100000000001), LanguageTag.FromString("en-GB"));
if (word != new WordId(472822766454))
{
    throw new InvalidOperationException("The word has the wrong identifier.");
}

if (Sign.Parse("gestured:more") != new Sign(SignModality.Gestured, new WordText("more")))
{
    throw new InvalidOperationException("The sign was read incorrectly.");
}

// Generate the parameterized measure's metadata in the consumer. A stored identifier can differ
// from the one that the public constructor would derive from the URI.
var stored = Measure<SpeechClarity, WordId>.FromStoredDefinition(new MeasureId(540188546050),
    new Uri("https://example.org/measures/word-clarity"), MeasurementLevel.Ordinal, "Clarity", "Word clarity", 7);
var wordMeasureInfo = LanguageContext.Default.WordMeasure;
var storedJson = JsonSerializer.Serialize(stored, wordMeasureInfo);
if (stored.Id == MeasureId.FromUri(stored.Uri) ||
    JsonSerializer.Deserialize(storedJson, wordMeasureInfo) is not { } restored ||
    restored.Id != stored.Id || restored.Sequence != stored.Sequence ||
    restored.CreateObservation(word, SpeechClarity.Clear).MeasureId != stored.Id ||
    JsonSerializer.Serialize(restored, wordMeasureInfo) != storedJson)
{
    throw new InvalidOperationException("The stored word measure did not round-trip.");
}

var resolver = JsonTypeInfoResolver.Combine(LanguageContext.Default, LanguageObservationShapes.TypeInfoResolver);
var options = LanguageObservationShapes.Registry.CreateJsonOptions(resolver);
RoundTrip(Binary.True, SpeechSound.VoicelessPostalveolarAffricate, MeasureType.BinarySpeechSound);
RoundTrip(BehaviorFrequency.Developing, word, MeasureType.BehaviorFrequencyWord);
RoundTrip(SpeechClarity.Clear, new SentenceId(142127808821), MeasureType.SpeechClaritySentence);
RoundTrip(Completeness.Partial, new ChecklistItemId(965675051366), MeasureType.CompletenessChecklistItem);

void RoundTrip<TValue, TParam>(TValue value, TParam parameter, MeasureType type)
    where TValue : struct, IParameterizedMeasureValue, IEquatable<TValue>
    where TParam : struct, IObservationParameter, IEquatable<TParam>
{
    Measure measure = new Measure<TValue, TParam>(
        new Uri($"https://example.org/measures/{type}"), MeasurementLevel.Ordinal, "Example", "An example.");
    var measureInfo = (JsonTypeInfo<Measure>)options.GetTypeInfo(typeof(Measure));
    var restoredMeasure = JsonSerializer.Deserialize(JsonSerializer.Serialize(measure, measureInfo), measureInfo);

    Observation observation = Observation.Create((Measure<TValue, TParam>)measure, parameter, value);
    var info = (JsonTypeInfo<Observation>)options.GetTypeInfo(typeof(Observation));
    var json = JsonSerializer.Serialize(observation, info);
    if (!measure.Equals(restoredMeasure) ||
        !json.StartsWith($"{{\"d\":{(int)type},", StringComparison.Ordinal) ||
        JsonSerializer.Deserialize(json, info) is not Observation<TValue, TParam> restored ||
        !restored.Equals(observation) || !restored.Parameter.Equals(parameter) || !restored.Value.Equals(value))
    {
        throw new InvalidOperationException($"The {type} observation did not round-trip.");
    }
}

[JsonSerializable(typeof(Measure))]
[JsonSerializable(typeof(Observation))]
[JsonSerializable(typeof(Measure<SpeechClarity, WordId>), TypeInfoPropertyName = "WordMeasure")]
internal sealed partial class LanguageContext : JsonSerializerContext;

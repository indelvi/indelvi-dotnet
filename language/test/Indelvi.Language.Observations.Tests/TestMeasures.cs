// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Indelvi.Observations;
using Indelvi.Speech;

namespace Indelvi.Language;

internal static class TestMeasures
{
    // Pin the ID used in stored JSON independently of the test URI.
    public static readonly Measure<Binary> BinaryMeasure = new(
        new MeasureId(203189995833),
        new Uri("https://example.test/measures/binary-measure"),
        MeasurementLevel.Nominal,
        "Test measure",
        "[subject] does something",
        10000);

    public static readonly Measure<Binary, SpeechSound> BinarySpeechSoundMeasure = new(
        new Uri("https://example.test/measures/binary-speech-sound-measure"),
        MeasurementLevel.Nominal,
        "Test measure",
        "[subject] does something",
        1000000);

    public static readonly Measure<Binary, WordId> BinaryWordMeasure = new(
        new Uri("https://example.test/measures/binary-word-measure"),
        MeasurementLevel.Nominal,
        "Test measure",
        "[subject] does something",
        100005050);

    public static readonly Measure<Binary, WordId> BinaryWordMeasure2 = new(
        new Uri("https://example.test/measures/binary-word-measure-2"),
        MeasurementLevel.Nominal,
        "Test measure",
        "[subject] does something",
        50610010);

    public static readonly Measure<Binary, SentenceId> BinarySentenceMeasure = new(
        new Uri("https://example.test/measures/binary-sentence-measure"),
        MeasurementLevel.Nominal,
        "Test measure",
        "[subject] does something",
        6081850);

    public static readonly Measure<Count> CountMeasure = new(
        new Uri("https://example.test/measures/count-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] does something");

    public static readonly Measure<Amount> AmountMeasure = new(
        new Uri("https://example.test/measures/amount-measure"),
        MeasurementLevel.Interval,
        "Test measure",
        "[subject] does something",
        80500,
        unit: "min");

    public static readonly Measure<BehaviorFrequency, SpeechSound> BehaviorFrequencySpeechSoundMeasure = new(
        new Uri("https://example.test/measures/frequency-speech-sound-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] does something",
        160900);

    public static readonly Measure<BehaviorFrequency> BehaviorFrequencyMeasure = new(
        new Uri("https://example.test/measures/frequency-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] does something",
        161000);

    public static readonly Measure<BehaviorFrequency, WordId> BehaviorFrequencyWordMeasure = new(
        new Uri("https://example.test/measures/frequency-word-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] does something",
        161100);

    public static readonly Measure<BehaviorFrequency, SentenceId> BehaviorFrequencySentenceMeasure = new(
        new Uri("https://example.test/measures/frequency-sentence-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] does something",
        161200);

    public static readonly Measure<SpeechClarity> SpeechClarityMeasure = new(
        new Uri("https://example.test/measures/speech-clarity-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is clear",
        170000);

    public static readonly Measure<SpeechClarity, SpeechSound> SpeechClaritySpeechSoundMeasure = new(
        new Uri("https://example.test/measures/speech-clarity-speech-sound-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is clear",
        170100);

    public static readonly Measure<SpeechClarity, WordId> SpeechClarityWordMeasure = new(
        new Uri("https://example.test/measures/speech-clarity-word-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is clear",
        170200);

    public static readonly Measure<SpeechClarity, SentenceId> SpeechClaritySentenceMeasure = new(
        new Uri("https://example.test/measures/speech-clarity-sentence-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is clear",
        170300);

    public static readonly Measure<Completeness> CompletenessMeasure = new(
        new Uri("https://example.test/measures/completeness-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is complete",
        180000);

    public static readonly Measure<Completeness, SpeechSound> CompletenessSpeechSoundMeasure = new(
        new Uri("https://example.test/measures/completeness-speech-sound-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is complete",
        180100);

    public static readonly Measure<Completeness, WordId> CompletenessWordMeasure = new(
        new Uri("https://example.test/measures/completeness-word-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is complete",
        180200);

    public static readonly Measure<Completeness, SentenceId> CompletenessSentenceMeasure = new(
        new Uri("https://example.test/measures/completeness-sentence-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is complete",
        180300);
}

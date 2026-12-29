// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Indelvi.Observations;
using Indelvi.Speech;

namespace Indelvi.Elements;

internal static class TestMeasures
{
    public static readonly Measure<Binary> BinaryMeasure = new(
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

    public static readonly Measure<Binary, ChecklistItemId> BinaryChecklistItemMeasure = new(
        new Uri("https://example.test/measures/binary-checklist-item-measure"),
        MeasurementLevel.Nominal,
        "Test measure",
        "[subject] does something",
        50610010);

    public static readonly Measure<Amount> AmountMeasure = new(
        new Uri("https://example.test/measures/amount-measure"),
        MeasurementLevel.Interval,
        "Test measure",
        "[subject] does something",
        80500,
        unit: "min");

    // Pin the ID used in stored JSON independently of the test URI.
    public static readonly Measure<BehaviorFrequency, SpeechSound> BehaviorFrequencySpeechSoundMeasure = Measure<BehaviorFrequency, SpeechSound>.FromStoredDefinition(
        new MeasureId(203189995833),
        new Uri("https://example.test/measures/frequency-speech-sound-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] does something",
        160900);

    public static readonly Measure<Completeness, WordId> CompletenessWordMeasure = new(
        new Uri("https://example.test/measures/completeness-word-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is complete",
        180200);
}

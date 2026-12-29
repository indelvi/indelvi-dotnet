// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

internal static class TestMeasures
{
    // Pin the IDs used in stored JSON independently of the test URIs.
    public static readonly Measure<Binary> BinaryMeasure = Measure<Binary>.FromStoredDefinition(
        new MeasureId(203189995833),
        new Uri("https://example.test/measures/binary-measure"),
        MeasurementLevel.Nominal,
        "Test measure",
        "[subject] does something",
        10000);

    public static readonly Measure<Binary> BinaryMeasure2 = Measure<Binary>.FromStoredDefinition(
        new MeasureId(203189995834),
        new Uri("https://example.test/measures/binary-measure-2"),
        MeasurementLevel.Nominal,
        "Test measure",
        "[subject] does something",
        120000);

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

    public static readonly Measure<BehaviorFrequency> BehaviorFrequencyMeasure = new(
        new Uri("https://example.test/measures/frequency-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] does something",
        161000);

    public static readonly Measure<SpeechClarity> SpeechClarityMeasure = new(
        new Uri("https://example.test/measures/speech-clarity-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is clear",
        170000);

    public static readonly Measure<Completeness> CompletenessMeasure = new(
        new Uri("https://example.test/measures/completeness-measure"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] is complete",
        180000);

    public static readonly Measure<Binary, TestParameter> BinaryWithParameter = new(
        new Uri("https://example.test/measures/binary"),
        MeasurementLevel.Nominal,
        "Test measure",
        "[subject] does something");

    public static readonly Measure<BehaviorFrequency, TestParameter> FrequencyWithParameter = new(
        new Uri("https://example.test/measures/frequency"),
        MeasurementLevel.Ordinal,
        "Test measure",
        "[subject] does something");
}

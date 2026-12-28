// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Indelvi.Observations;

namespace Indelvi.Elements;

public sealed class ObservationComparerTests
{
    [Fact]
    public void Measurement_DifferentParameterTypesWithSameToString_OrderReversesWithTheArguments()
    {
        var cmp = ObservationComparer.Measurement;
        var wordMeasure = new Measure<Binary, WordId>(
            new Uri("https://example.test/measures/shared-id-measure"),
            MeasurementLevel.Nominal,
            "Word measure",
            "[subject] knows word",
            999999);
        var sentenceMeasure = new Measure<Binary, SentenceId>(
            new Uri("https://example.test/measures/shared-id-measure"),
            MeasurementLevel.Nominal,
            "Sentence measure",
            "[subject] knows sentence",
            999999);

        var wordObs = Observation.Create(wordMeasure, new WordId(100000000001), true);
        var sentenceObs = Observation.Create(sentenceMeasure, new SentenceId(100000000001), true);

        var ab = cmp.Compare(wordObs, sentenceObs);
        var ba = cmp.Compare(sentenceObs, wordObs);

        Assert.NotEqual(0, ab);
        Assert.Equal(-Math.Sign(ab), Math.Sign(ba));
    }
}

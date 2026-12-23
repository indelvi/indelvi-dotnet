// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Indelvi.Observations;

namespace Indelvi.Language;

public sealed class BinaryWordObservationTests
{
    [Fact]
    public void CanSerializeAndDeserialize()
    {
        var obs = Observation.Create(TestMeasures.BinaryWordMeasure, (WordId)420048260031uL, true);
        AssertJson.Roundtrip(obs);
    }

    [Fact]
    public void JsonRoundtrip_WithContext()
    {
        var obs = Observation.Create(TestMeasures.BinaryWordMeasure, (WordId)420048260031uL, true);
        AssertJson.Roundtrip(obs, JsonContext.Default);
    }
}

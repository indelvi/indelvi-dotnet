// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class MeasureTests
{
    private static readonly Uri s_measureUri = new("https://example.test/measures/measure");

    [Fact]
    public void ExplicitId_BothMeasureShapesRejectDefault()
    {
        _ = Assert.Throws<ArgumentException>("id", () =>
            new Measure<Count>(default, s_measureUri, MeasurementLevel.Ordinal, "Count", "Counts items", 0));
        _ = Assert.Throws<ArgumentException>("id", () =>
            new Measure<Binary, TestParameter>(default, s_measureUri, MeasurementLevel.Nominal, "Present", "Is present", 0));
    }

    [Fact]
    public void Deserialize_MissingId_RejectsDefinition()
    {
        const string json = """
            {"uri":"https://example.test/measure","level":"ordinal","name":"Count","statement":"Counts items","sequence":0}
            """;

        _ = Assert.Throws<ArgumentException>("id", () => JsonSerializer.Deserialize(json, JsonContext.Default.MeasureCount));
    }

    [Fact]
    public void CanSerializeAndDeserialize_Binary()
    {
        var measure = new Measure<Binary>(s_measureUri, MeasurementLevel.Nominal, "Test measure", "[subject] does something");
        AssertJson.Roundtrip(measure);
    }

    [Fact]
    public void JsonRoundtrip_WithContext_Binary()
    {
        var measure = new Measure<Binary>(s_measureUri, MeasurementLevel.Nominal, "Test measure", "[subject] does something");
        AssertJson.Roundtrip(measure, JsonContext.Default);
    }

    [Fact]
    public void CanCreateObservation_Binary()
    {
        var measure = new Measure<Binary>(s_measureUri, MeasurementLevel.Nominal, "Test measure", "[subject] does something");
        var obs = measure.CreateObservation(true);
        Assert.Equal(measure.Id, obs.MeasureId);
        Assert.True(obs.Value);
    }

    [Fact]
    public void CanSerializeAndDeserialize_Amount()
    {
        var measure = new Measure<Amount>(s_measureUri, MeasurementLevel.Ordinal, "Test measure", "[subject] does something");
        AssertJson.Roundtrip(measure);
    }

    [Fact]
    public void JsonRoundtrip_WithContext_Amount()
    {
        var measure = new Measure<Amount>(s_measureUri, MeasurementLevel.Ordinal, "Test measure", "[subject] does something");
        AssertJson.Roundtrip(measure, JsonContext.Default);
    }

    [Fact]
    public void CanCreateObservation_Amount()
    {
        var measure = new Measure<Amount>(s_measureUri, MeasurementLevel.Ordinal, "Test measure", "[subject] does something");
        var obs = measure.CreateObservation((Amount)42.123m);
        Assert.Equal(measure.Id, obs.MeasureId);
        Assert.Equal((Amount)42.123m, obs.Value);
    }

    [Fact]
    public void JsonRoundtrip_BehaviorFrequency()
    {
        var measure = new Measure<BehaviorFrequency>(s_measureUri, MeasurementLevel.Ordinal, "Test measure", "[subject] does something");

        AssertJson.Roundtrip(measure, JsonContext.Default);
    }

    [Fact]
    public void Equals_SameId_ReturnsTrueAndMatchesHashCode()
    {
        var a = new Measure<Binary>(s_measureUri, MeasurementLevel.Nominal, "A", "[subject] does A");
        var b = new Measure<Binary>(a.Id, s_measureUri, MeasurementLevel.Nominal, "B (different name)", "[subject] does B", 0);

        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentId_ReturnsFalse()
    {
        var a = new Measure<Binary>(s_measureUri, MeasurementLevel.Nominal, "Test", "[subject] does something");
        var b = new Measure<Binary>(new Uri("https://example.test/measures/other"), MeasurementLevel.Nominal, "Test", "[subject] does something");

        Assert.False(a.Equals(b));
        Assert.False(a.Equals((object)b));
    }

    [Fact]
    public void Equals_DifferentType_ReturnsFalse()
    {
        var a = new Measure<Binary>(s_measureUri, MeasurementLevel.Nominal, "Test", "[subject] does something");
        Assert.False(a.Equals("not a measure"));
    }

    [Fact]
    public void JsonRoundtrip_BehaviorFrequency_Polymorphic()
    {
        Measure measure = new Measure<BehaviorFrequency>(s_measureUri, MeasurementLevel.Ordinal, "Test measure", "[subject] does something");

        var json = JsonSerializer.Serialize(measure);

        var deserialized = JsonSerializer.Deserialize<Measure>(json);

        Assert.NotNull(deserialized);

        var measureDeserialized = Assert.IsType<Measure<BehaviorFrequency>>(deserialized);

        Assert.Equal(measure.Id, measureDeserialized.Id);
        Assert.Equal(measure.Uri, measureDeserialized.Uri);
        Assert.Equal(measure.MeasurementLevel, measureDeserialized.MeasurementLevel);
        Assert.Equal(measure.Name, measureDeserialized.Name);
        Assert.Equal(measure.Statement, measureDeserialized.Statement);
    }

    [Fact]
    public void JsonRoundtrip_WithContext_Count()
    {
        AssertJson.Roundtrip(TestMeasures.CountMeasure, JsonContext.Default);
    }

    [Fact]
    public void JsonRoundtrip_WithContext_BehaviorFrequencyMeasure()
    {
        AssertJson.Roundtrip(TestMeasures.BehaviorFrequencyMeasure, JsonContext.Default);
    }

    [Fact]
    public void JsonRoundtrip_WithContext_SpeechClarity()
    {
        AssertJson.Roundtrip(TestMeasures.SpeechClarityMeasure, JsonContext.Default);
    }

    [Fact]
    public void JsonRoundtrip_WithContext_Completeness()
    {
        AssertJson.Roundtrip(TestMeasures.CompletenessMeasure, JsonContext.Default);
    }

    public static TheoryData<Measure, Type> PolymorphicCases { get; } = new()
    {
        { TestMeasures.BinaryMeasure, typeof(Measure<Binary>) },
        { TestMeasures.BehaviorFrequencyMeasure, typeof(Measure<BehaviorFrequency>) },
        { TestMeasures.CountMeasure, typeof(Measure<Count>) },
        { TestMeasures.AmountMeasure, typeof(Measure<Amount>) },
        { TestMeasures.SpeechClarityMeasure, typeof(Measure<SpeechClarity>) },
        { TestMeasures.CompletenessMeasure, typeof(Measure<Completeness>) },
    };

    [Theory]
    [MemberData(nameof(PolymorphicCases))]
    public void JsonRoundtrip_Polymorphic_ResolvesBackToConcreteType(Measure measure, Type expected)
    {
        ArgumentNullException.ThrowIfNull(measure);
        var json = JsonSerializer.Serialize(measure);

        var deserialized = JsonSerializer.Deserialize<Measure>(json);

        Assert.NotNull(deserialized);
        Assert.IsType(expected, deserialized);
        Assert.Equal(measure.Id, deserialized.Id);
        Assert.Equal(measure.Uri, deserialized.Uri);
        Assert.Equal(measure.MeasurementLevel, deserialized.MeasurementLevel);
        Assert.Equal(measure.Name, deserialized.Name);
        Assert.Equal(measure.Statement, deserialized.Statement);
    }
}

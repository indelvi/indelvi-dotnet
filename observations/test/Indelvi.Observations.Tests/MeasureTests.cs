// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class MeasureTests
{
    private static readonly Uri s_measureUri = new("https://example.test/measures/measure");

    [Fact]
    public void FromStoredDefinitionPreservesTheSuppliedIdentityAndMetadata()
    {
        var id = new MeasureId(540188546050);
        var plain = Measure<Amount>.FromStoredDefinition(
            id, s_measureUri, MeasurementLevel.Ratio, "Practice", "Duration", 7, "min", isExtensive: true);
        var parameterized = Measure<Binary, TestParameter>.FromStoredDefinition(
            id, s_measureUri, MeasurementLevel.Nominal, "Present", "Is present", 3);

        Assert.NotEqual(MeasureId.FromUri(s_measureUri), id);
        Assert.Equal(id, plain.Id);
        Assert.Equal(7u, plain.Sequence);
        Assert.Equal("min", plain.Unit);
        Assert.True(plain.IsExtensive);
        Assert.Equal(id, parameterized.Id);
        Assert.Equal(3u, parameterized.Sequence);
        Assert.Null(parameterized.Unit);
        Assert.False(parameterized.IsExtensive);
    }

    [Fact]
    public void FromStoredDefinitionReportsArgumentErrorsForInvalidIdentifiers()
    {
        _ = Assert.Throws<ArgumentException>("id", () => Measure<Count>.FromStoredDefinition(
            default, s_measureUri, MeasurementLevel.Ordinal, "Count", "Counts items", 0));
        _ = Assert.Throws<ArgumentException>("id", () => Measure<Binary, TestParameter>.FromStoredDefinition(
            default, s_measureUri, MeasurementLevel.Nominal, "Present", "Is present", 0));
    }

    [Fact]
    public void ExplicitId_BothMeasureShapesRejectDefault()
    {
        _ = Assert.Throws<ArgumentException>("id", () =>
            new Measure<Count>(default, s_measureUri, MeasurementLevel.Ordinal, "Count", "Counts items", 0));
        _ = Assert.Throws<ArgumentException>("id", () =>
            new Measure<Binary, TestParameter>(default, s_measureUri, MeasurementLevel.Nominal, "Present", "Is present", 0));
    }

    [Fact]
    public void MissingUri_IsNamed()
    {
        _ = Assert.Throws<ArgumentNullException>("uri", () =>
            new Measure<Count>(null!, MeasurementLevel.Ordinal, "Count", "Counts items"));
        _ = Assert.Throws<ArgumentNullException>("uri", () =>
            new Measure<Binary, TestParameter>(null!, MeasurementLevel.Nominal, "Present", "Is present"));
    }

    // The two constructors that take an identifier have the same parameter names.
    [Fact]
    public void ExplicitId_NamedArgumentsSelectTheConstructorThatThrowsArgumentException()
    {
        _ = Assert.Throws<ArgumentException>("id", () => new Measure<Count>(
            id: default, uri: s_measureUri, measurementLevel: MeasurementLevel.Ordinal, name: "Count",
            statement: "Counts items", sequence: 0));
        _ = Assert.Throws<ArgumentException>("id", () => new Measure<Binary, TestParameter>(
            id: default, uri: s_measureUri, measurementLevel: MeasurementLevel.Nominal, name: "Present",
            statement: "Is present", sequence: 0));
    }

    // A web application reports JsonException as a bad request and any other exception as a server error.
    [Theory]
    [InlineData("\"id\":540188546050,", "")]
    [InlineData("\"uri\":\"https://example.test/measure\",", "")]
    [InlineData("\"https://example.test/measure\"", "null")]
    [InlineData("\"Practice\"", "\" \"")]
    [InlineData("\"Duration\"", "null")]
    [InlineData("\"level\":\"ratio\",", "")]
    [InlineData("\"min\"", "\"m in\"")]
    [InlineData("\"ratio\"", "\"ordinal\"")]
    [InlineData("\"level\":\"ratio\",\"unit\":\"min\"", "\"level\":\"interval\"")]
    public void Deserialize_InvalidDefinition_ThrowsJsonException(string valid, string invalid)
    {
        const string definition = """
            "id":540188546050,"uri":"https://example.test/measure","name":"Practice","statement":"Duration","level":"ratio","unit":"min","extensive":true
            """;
        var changed = definition.Replace(valid, invalid, StringComparison.Ordinal);
        Assert.NotEqual(definition, changed);

        Assert.NotNull(JsonSerializer.Deserialize("{" + definition + "}", JsonContext.Default.MeasureAmount));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Measure<Amount>>("{" + changed + "}"));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize("{" + changed + "}", JsonContext.Default.MeasureAmount));

        var polymorphic = $$"""{"type":{{(int)MeasureType.Amount}},{{changed}}}""";
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Measure>(polymorphic));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(polymorphic, JsonContext.Default.Measure));
    }

    [Fact]
    public void Deserialize_InvalidDefinitionWithAParameter_ThrowsJsonException()
    {
        const string json = """
            {"uri":"https://example.test/measure","level":"nominal","name":"Present","statement":"Is present"}
            """;

        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Measure<Binary, TestParameter>>(json));
        _ = Assert.Throws<JsonException>(
            () => JsonSerializer.Deserialize(json, JsonContext.Default.MeasureBinaryTestParameter));
    }

    [Fact]
    public void CanCreateObservation_Binary()
    {
        var measure = new Measure<Binary>(s_measureUri, MeasurementLevel.Nominal, "Test measure", "[subject] does something");
        var obs = measure.CreateObservation(true);
        Assert.Equal(measure.Id, obs.MeasureId);
        Assert.Equal(Binary.True, obs.Value);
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

    public static TheoryData<Measure> DefaultShapes { get; } =
    [
        TestMeasures.BinaryMeasure,
        TestMeasures.BehaviorFrequencyMeasure,
        TestMeasures.CountMeasure,
        TestMeasures.AmountMeasure,
        TestMeasures.SpeechClarityMeasure,
        TestMeasures.CompletenessMeasure,
    ];

    [Theory]
    [MemberData(nameof(DefaultShapes))]
    public void JsonRoundtrip_KeepsTheDefinitionAndItsType(Measure measure)
    {
        ArgumentNullException.ThrowIfNull(measure);
        var type = measure.GetType();

        Measure?[] copies =
        [
            JsonSerializer.Deserialize<Measure>(JsonSerializer.Serialize(measure)),
            JsonSerializer.Deserialize(
                JsonSerializer.Serialize(measure, JsonContext.Default.Measure), JsonContext.Default.Measure),
            (Measure?)JsonSerializer.Deserialize(JsonSerializer.Serialize(measure, type), type),
            (Measure?)JsonSerializer.Deserialize(
                JsonSerializer.Serialize(measure, type, JsonContext.Default), type, JsonContext.Default),
        ];

        Assert.All(copies, copy =>
        {
            Assert.IsType(type, copy);

            // A measure's equality compares its identifier. Equivalent compares the rest of the definition.
            Assert.Equal(measure, copy);
            Assert.Equivalent(measure, copy, strict: true);
        });
    }
}

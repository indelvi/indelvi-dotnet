// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Indelvi.Observations;

public sealed class CompactObservationTests
{
    private static readonly JsonSerializerOptions s_ignoreDefaults = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
    };

    [Theory]
    [InlineData(101, "\"0\"")]
    [InlineData(1001, "0")]
    [InlineData(2001, "0")]
    [InlineData(2010, "0")]
    [InlineData(3001, "10")]
    [InlineData(4001, "10")]
    public void LegacyAnswersRoundTripButAnOmittedValueIsNeverAnAnswer(int discriminator, string value)
    {
        var prefix = $$"""{"d":{{discriminator}},"i":1,"t":946684800000,"m":203189995833""";
        var json = prefix + ",\"v\":" + value + "}";
        var incomplete = prefix + "}";

        var reflected = JsonSerializer.Deserialize<Observation>(json);
        var generated = JsonSerializer.Deserialize(json, JsonContext.Default.Observation);
        Assert.NotNull(reflected);
        Assert.Equal(reflected, generated);
        Assert.Null(reflected.Recorded);
        Assert.Equal(json, JsonSerializer.Serialize(reflected));
        Assert.Equal(json, JsonSerializer.Serialize(generated!, JsonContext.Default.Observation));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Observation>(incomplete));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(incomplete, JsonContext.Default.Observation));
    }

    // The compact form leaves out a missing recording time and a zero sequence number.
    [Fact]
    public void StrictOptionsReadTheCompactFormOnlyWhenTheyAllowOmittedValues()
    {
        var first = new Measure<Binary>(new Uri("https://example.org/first"), MeasurementLevel.Nominal, "name", "statement");
        var measure = JsonSerializer.Serialize<Measure>(first);
        var observation = JsonSerializer.Serialize<Observation>(new Observation<Binary>(
            ObservationId.FromInt64(1), Observation.MinimumObservationTime, null, first.Id, true));
        Assert.DoesNotContain("\"r\":", observation, StringComparison.Ordinal);
        Assert.DoesNotContain("\"sequence\":", measure, StringComparison.Ordinal);

        _ = Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<Observation>(observation, JsonSerializerOptions.Strict));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Measure>(measure, JsonSerializerOptions.Strict));

        var options = new JsonSerializerOptions(JsonSerializerOptions.Strict) { RespectRequiredConstructorParameters = false };
        Assert.Null(JsonSerializer.Deserialize<Observation>(observation, options)!.Recorded);
        Assert.Equal(first, JsonSerializer.Deserialize<Measure>(measure, options));
    }

    [Theory]
    [InlineData(/*lang=json,strict*/ """{"i":1,"t":946684800000,"m":203189995833,"v":"0"}""")]
    [InlineData(/*lang=json,strict*/ """{"i":1,"t":946684800000,"m":203189995833,"p":{"Value":0}}""")]
    public void TargetedAnswersRequireBothParameterAndValue(string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Observation<Binary, TestParameter>>(json));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, JsonContext.Default.ObservationBinaryTestParameter));
    }

    [Fact]
    public void InitializingAValueCannotBypassRatingValidation()
    {
        _ = Assert.Throws<ArgumentException>(() =>
            new Observation<SpeechClarity>(TestMeasures.SpeechClarityMeasure, SpeechClarity.Clear, TimeProvider.System)
            {
                Value = default,
            });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompactOptionsRejectDuplicateFieldsAndReadLegacyTargets(bool generated)
    {
        var shapes = ObservationShapeRegistry.Default.WithShapes(
            [ObservationShape.Create<Binary, TestParameter>(TestParameter.BinaryMeasureType)]);
        IJsonTypeInfoResolver resolver = generated ? JsonContext.Default : new DefaultJsonTypeInfoResolver();
        var options = shapes.CreateJsonOptions(resolver);
        const string json = """{"d":112,"i":1,"t":946684800000,"m":203189995833,"p":{"Value":0},"v":"0"}""";
        var answer = JsonSerializer.Deserialize<Observation>(json, options);
        Assert.Equal(json, JsonSerializer.Serialize(answer, options));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Observation>(
            """{"d":112,"i":1,"t":946684800000,"m":203189995833,"v":"0"}""", options));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Observation>(
            """{"d":112,"i":1,"t":946684800000,"m":203189995833,"p":{"Value":0},"p":{"Value":1},"v":"0"}""", options));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Observation>(
            """{"d":2010,"i":1,"t":946684800000,"m":203189995833,"v":90,"v":0}""", options));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Observation>(
            """{"d":2010,"i":1,"t":946684800000,"m":203189995833,"v":90,"\u0076":90}""", options));
    }

    // System.Text.Json throws NotSupportedException here, which a web application reports as its own fault.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompactOptionsRejectADocumentWithoutALeadingDiscriminator(bool generated)
    {
        IJsonTypeInfoResolver resolver = generated ? JsonContext.Default : new DefaultJsonTypeInfoResolver();
        var options = ObservationShapeRegistry.Default.CreateJsonOptions(resolver);

        foreach (var json in new[]
        {
            "{}",
            /*lang=json,strict*/ """{"i":1,"t":946684800000,"m":203189995833,"v":0}""",
            /*lang=json,strict*/ """{"i":1,"t":946684800000,"m":203189995833,"v":0,"d":2001}""",
        })
        {
            var error = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Observation>(json, options));
            Assert.Contains("('d')", error.Message, StringComparison.Ordinal);
        }

        var missing = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Measure>("{}", options));
        Assert.Contains("('type')", missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADefaultValueAndParameterRemainExplicitEvenWhenIgnoringDefaults()
    {
        const string json = """{"i":1,"t":946684800000,"m":203189995833,"p":{"Value":0},"v":"0"}""";
        var row = JsonSerializer.Deserialize(json, JsonContext.Default.ObservationBinaryTestParameter);
        Assert.NotNull(row);
        Assert.Equal(Binary.False, row.Value);
        Assert.Equal(new TestParameter(0), row.Parameter);
        Assert.Equal(json, JsonSerializer.Serialize(row));
        var copy = JsonSerializer.Deserialize<Observation<Binary, TestParameter>>(JsonSerializer.Serialize(row, s_ignoreDefaults));
        Assert.Equal(row, copy);
    }
}

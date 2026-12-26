// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

public sealed partial class GroundPointTests
{
    private static readonly JsonSerializerOptions s_ignoreDefaults = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };
    private static readonly JsonSerializerOptions s_preserve = new() { ReferenceHandler = ReferenceHandler.Preserve };
    private static readonly JsonSerializerOptions s_unique = new() { AllowDuplicateProperties = false };
    private static readonly JsonSerializerOptions s_closed = new() { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void JsonRoundtrip_PreservesCoordinatesAndAccuracy(double accuracyInMeters)
    {
        var point = new GroundPoint(51.5, -0.1, Length.FromMeters(accuracyInMeters));

        var restored = JsonSerializer.Deserialize<GroundPoint>(JsonSerializer.Serialize(point));

        Assert.Equal(point, restored);
    }

    // Reading a missing coordinate as zero would record a place in the Gulf of Guinea.
    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData(/*lang=json,strict*/ """{"longitude":2,"accuracy":"3 m"}""")]
    [InlineData(/*lang=json,strict*/ """{"latitude":1,"accuracy":"3 m"}""")]
    [InlineData(/*lang=json,strict*/ """{"latitude":90.5,"longitude":2,"accuracy":"3 m"}""")]
    [InlineData(/*lang=json,strict*/ """{"latitude":1,"longitude":-180.5,"accuracy":"3 m"}""")]
    [InlineData(/*lang=json,strict*/ """{"latitude":1e999,"longitude":2,"accuracy":"3 m"}""")]
    public void Json_WithAMissingOrInvalidCoordinate_IsRejected(string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<GroundPoint>(json));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, PointContext.Default.GroundPoint));
    }

    // Leaving out a zero would make the point unreadable.
    [Theory]
    [InlineData(51.5, 0)]
    [InlineData(0, -0.25)]
    [InlineData(0, 0)]
    public void Json_HoldsAZeroCoordinateWhenTheOptionsIgnoreDefaults(double latitude, double longitude)
    {
        var point = new GroundPoint(latitude, longitude, Length.Zero);

        var json = JsonSerializer.Serialize(point, s_ignoreDefaults);

        Assert.Equal(point, JsonSerializer.Deserialize<GroundPoint>(json, s_ignoreDefaults));
        Assert.Equal(point, JsonSerializer.Deserialize<GroundPoint>(json));
    }

    [Fact]
    public void StrictJsonStillTreatsOnlyAccuracyAsOptional()
    {
        var point = new GroundPoint(51.5, 0, Length.Zero);
        var json = JsonSerializer.Serialize(point, s_ignoreDefaults);

        Assert.Equal(/*lang=json,strict*/ """{"latitude":51.5,"longitude":0}""", json);
        Assert.Equal(point, JsonSerializer.Deserialize<GroundPoint>(json, JsonSerializerOptions.Strict));
        _ = Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<GroundPoint>("""{"latitude":51.5}""", JsonSerializerOptions.Strict));
    }

    [Fact]
    public void Json_FollowsTheCallersOptions()
    {
        const string text = /*lang=json,strict*/ """{"Latitude":"51.5","LONGITUDE":-0.25}""";
        const string repeated = """{"latitude":1,"latitude":51.5,"longitude":-0.25}""";
        const string extra = /*lang=json,strict*/ """{"latitude":51.5,"longitude":-0.25,"altitude":[1]}""";
        var point = new GroundPoint(51.5, -0.25, Length.Zero);

        Assert.Equal(point, JsonSerializer.Deserialize<GroundPoint>(text, JsonSerializerOptions.Web));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<GroundPoint>(text));
        Assert.Equal(point, JsonSerializer.Deserialize<GroundPoint>(repeated));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<GroundPoint>(repeated, s_unique));
        Assert.Equal(point, JsonSerializer.Deserialize<GroundPoint>(extra));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<GroundPoint>(extra, s_closed));
        Assert.Null(JsonSerializer.Deserialize<GroundPoint?>("null"));
    }

    [Fact]
    public void Json_KeepsItsFormAndReadsAnOmittedAccuracyAsZero()
    {
        var point = new GroundPoint(51.5, -0.25, Length.FromMeters(5));

        const string json = /*lang=json,strict*/ """{"latitude":51.5,"longitude":-0.25,"accuracy":"5000 mm"}""";

        Assert.Equal(json, JsonSerializer.Serialize(point));
        Assert.Equal(json, JsonSerializer.Serialize(point, PointContext.Default.GroundPoint));
        Assert.Equal(json, JsonSerializer.Serialize(point, s_preserve));
        Assert.Equal(point, JsonSerializer.Deserialize(json, PointContext.Default.GroundPoint));
        Assert.Equal(
            new GroundPoint(51.5, -0.25, Length.Zero),
            JsonSerializer.Deserialize<GroundPoint>("""{"longitude":-0.25,"latitude":51.5}"""));
    }

    [Fact]
    public void New_ShouldConstruct()
    {
        // Arrange
        const double longitude = 1;
        const double latitude = 2;
        var accuracy = Length.FromMeters(5);

        // Act
        var point = new GroundPoint(latitude, longitude, accuracy);

        // Assert
        Assert.Equal(latitude, point.Latitude);
        Assert.Equal(longitude, point.Longitude);
        Assert.Equal(accuracy, point.Accuracy);
    }

    [Theory]
    [InlineData(-90, -180)]
    [InlineData(90, 180)]
    [InlineData(0, 0)]
    public void New_AcceptsBoundaryValues(double latitude, double longitude)
    {
        var point = new GroundPoint(latitude, longitude, Length.FromMeters(1));
        Assert.Equal(latitude, point.Latitude);
        Assert.Equal(longitude, point.Longitude);
    }

    [Theory]
    [InlineData(-91)]
    [InlineData(91)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void New_ThrowsForInvalidLatitude(double latitude)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(
            () => new GroundPoint(latitude, 0, Length.FromMeters(1)));
    }

    [Theory]
    [InlineData(-181)]
    [InlineData(181)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void New_ThrowsForInvalidLongitude(double longitude)
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(
            () => new GroundPoint(0, longitude, Length.FromMeters(1)));
    }

    [JsonSerializable(typeof(GroundPoint))]
    private sealed partial class PointContext : JsonSerializerContext;
}

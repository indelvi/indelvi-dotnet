// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

public sealed class GroundPointTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void JsonRoundtrip_PreservesCoordinatesAndAccuracy(double accuracyInMeters)
    {
        var point = new GroundPoint(51.5, -0.1, Length.FromMetres(accuracyInMeters));

        var restored = JsonSerializer.Deserialize<GroundPoint>(JsonSerializer.Serialize(point));

        Assert.Equal(point, restored);
    }

    // Reading a missing coordinate as zero would record a place in the Gulf of Guinea.
    [Theory]
    [InlineData("{}")]
    [InlineData(/*lang=json,strict*/ """{"longitude":2,"accuracy":"3 m"}""")]
    [InlineData(/*lang=json,strict*/ """{"latitude":1,"accuracy":"3 m"}""")]
    [InlineData(/*lang=json,strict*/ """{"latitude":90.5,"longitude":2,"accuracy":"3 m"}""")]
    [InlineData(/*lang=json,strict*/ """{"latitude":1,"longitude":-180.5,"accuracy":"3 m"}""")]
    [InlineData(/*lang=json,strict*/ """{"latitude":1e999,"longitude":2,"accuracy":"3 m"}""")]
    public void Json_WithAMissingOrInvalidCoordinate_IsRejected(string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<GroundPoint>(json));
    }

    [Fact]
    public void Json_KeepsItsFormAndReadsAnOmittedAccuracyAsZero()
    {
        var point = new GroundPoint(51.5, -0.25, Length.FromMetres(5));

        Assert.StartsWith("""{"latitude":51.5,"longitude":-0.25,"accuracy":""", JsonSerializer.Serialize(point), StringComparison.Ordinal);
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
        var accuracy = Length.FromMetres(5);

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
        var point = new GroundPoint(latitude, longitude, Length.FromMetres(1));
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
            () => new GroundPoint(latitude, 0, Length.FromMetres(1)));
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
            () => new GroundPoint(0, longitude, Length.FromMetres(1)));
    }
}

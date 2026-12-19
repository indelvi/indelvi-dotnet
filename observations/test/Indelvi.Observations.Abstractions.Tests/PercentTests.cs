// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class PercentTests
{
    [Fact]
    public void SerializesToNumber()
    {
        var value = (Percent)37.57852m;
        var json = JsonSerializer.Serialize(value);
        Assert.Equal(value.ToString(null, CultureInfo.InvariantCulture), json);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 0.5)]
    [InlineData(100, 1)]
    [InlineData(-100, -1)]
    [InlineData(25, 0.25)]
    public void ToSignedRatio_DividesByOneHundred(double percent, double expectedRatio)
    {
        var value = (Percent)(decimal)percent;
        var ratio = value.ToSignedRatio();
        Assert.Equal((decimal)expectedRatio, (decimal)ratio);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.5, 50)]
    [InlineData(1, 100)]
    [InlineData(-1, -100)]
    [InlineData(0.25, 25)]
    public void FromSignedRatio_MultipliesByOneHundred(double ratio, double expectedPercent)
    {
        var value = (SignedRatio)(decimal)ratio;
        var percent = Percent.FromSignedRatio(value);
        Assert.Equal((decimal)expectedPercent, (decimal)percent);
    }

    [Fact]
    public void ToSignedRatio_FromSignedRatio_Roundtrip()
    {
        var original = (SignedRatio)0.37m;
        var roundtripped = Percent.FromSignedRatio(original).ToSignedRatio();
        Assert.Equal(original, roundtripped);
    }
}

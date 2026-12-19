// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class SignedRatioTests
{
    [Fact]
    public void SerializesToNumber()
    {
        var value = (SignedRatio)0.57852m;
        var json = JsonSerializer.Serialize(value);
        Assert.Equal(value.ToString(null, CultureInfo.InvariantCulture), json);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.5, 50)]
    [InlineData(1, 100)]
    [InlineData(-1, -100)]
    public void ToPercent_MultipliesByOneHundred(double ratio, double expectedPercent)
    {
        var value = (SignedRatio)(decimal)ratio;
        var percent = value.ToPercent();
        Assert.Equal((decimal)expectedPercent, (decimal)percent);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 0.5)]
    [InlineData(100, 1)]
    [InlineData(-100, -1)]
    public void FromPercent_DividesByOneHundred(double percent, double expectedRatio)
    {
        var value = (Percent)(decimal)percent;
        var ratio = SignedRatio.FromPercent(value);
        Assert.Equal((decimal)expectedRatio, (decimal)ratio);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-0.5)]
    [InlineData(0)]
    [InlineData(1)]
    public void A_signed_value_round_trips(double ratio)
    {
        var value = new SignedRatio((decimal)ratio);

        Assert.Equal((decimal)ratio, value.GetSignedRatio());
        Assert.Equal(value, JsonSerializer.Deserialize<SignedRatio>(JsonSerializer.Serialize(value)));
    }

    [Theory]
    [InlineData(-1.000001)]
    [InlineData(1.000001)]
    public void Rejects_a_value_outside_minus_one_to_one(double ratio)
    {
        Assert.False(SignedRatio.IsValidValue((decimal)ratio));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SignedRatio((decimal)ratio));
    }

    [Fact]
    public void ValueType_IsSignedRatio()
    {
        Assert.Equal(MeasurementValueType.SignedRatio, SignedRatio.Zero.ValueType);
        Assert.Equal(MeasurementLevel.Absolute, SignedRatio.Zero.StrongestLevel);
        Assert.Equal(IObservationValue.MinSignedRatio, new SignedRatio(-1m).GetSignedRatio());
        Assert.Equal(IObservationValue.MaxSignedRatio, new SignedRatio(1m).GetSignedRatio());
    }

    [Fact]
    public void GetProportion_ThrowsValueTypeMismatchException()
    {
        IObservationValue value = new SignedRatio(0.5m);

        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetProportion());
        _ = Assert.Throws<ValueTypeMismatchException>(() => value.GetCategory());
    }
}

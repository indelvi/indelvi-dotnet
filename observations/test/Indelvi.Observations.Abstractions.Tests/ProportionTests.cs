// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public sealed class ProportionTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(0.25)]
    [InlineData(1)]
    public void Accepts_a_value_from_zero_to_one(double value)
    {
        var proportion = new Proportion((decimal)value);

        Assert.Equal((decimal)value, proportion.GetProportion());
        Assert.True(Proportion.IsValidValue((decimal)value));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-0.000001)]
    [InlineData(1.000001)]
    [InlineData(100)]
    public void Rejects_a_negative_value_or_one_above_one(double value)
    {
        Assert.False(Proportion.IsValidValue((decimal)value));
        Assert.False(Proportion.TryFromValue((decimal)value, out _));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new Proportion((decimal)value));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("-0.000001")]
    [InlineData("1.000001")]
    public void A_number_outside_zero_to_one_does_not_read_from_json(string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Proportion>(json));
    }

    [Fact]
    public void SerializesToNumber()
    {
        var value = new Proportion(0.57852m);

        Assert.Equal("0.57852", JsonSerializer.Serialize(value));

        foreach (var original in new[] { value, Proportion.Zero, Proportion.One })
        {
            Assert.Equal(original, JsonSerializer.Deserialize<Proportion>(JsonSerializer.Serialize(original)));
        }
    }

    [Fact]
    public void Zero_and_one_are_the_bounds()
    {
        Assert.Equal(IObservationValue.MinProportion, Proportion.Zero.GetProportion());
        Assert.Equal(IObservationValue.MaxProportion, Proportion.One.GetProportion());
        Assert.True(Proportion.Zero < Proportion.One);
    }

    [Fact]
    public void ValueType_IsProportion()
    {
        Assert.Equal(MeasurementValueType.Proportion, Proportion.One.ValueType);
        Assert.Equal(MeasurementLevel.Absolute, Proportion.One.StrongestLevel);
    }
}

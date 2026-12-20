// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations.EntityFrameworkCore.Tests;

public sealed class ValueConverterTests
{
    [Theory]
    [InlineData((long)ObservationId.MinIdValue)]
    [InlineData((long)ObservationId.MaxIdValue)]
    public void ObservationIdsRoundTripAtBothLimits(long value)
    {
        var id = ObservationId.FromInt64(value);
        Assert.Equal(value, ObservationIdToInt64Converter.ConvertTo(id));
        Assert.Equal(id, ObservationIdToInt64Converter.ConvertFrom(value));
    }

    [Theory]
    [InlineData((long)MeasureId.MinIdValue)]
    [InlineData((long)MeasureId.MaxIdValue)]
    public void MeasureIdsRoundTripAtBothLimits(long value)
    {
        var id = MeasureId.FromInt64(value);
        Assert.Equal(value, MeasureIdToInt64Converter.ConvertTo(id));
        Assert.Equal(id, MeasureIdToInt64Converter.ConvertFrom(value));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData((long)Count.MaxValue)]
    public void CountsRoundTripAtBothLimits(long value)
    {
        var count = Count.FromValue(value);
        Assert.Equal(value, CountToInt64Converter.ConvertTo(count));
        Assert.Equal(count, CountToInt64Converter.ConvertFrom(value));
    }

    [Fact]
    public void AmountsRoundTripWithoutRounding()
    {
        foreach (var value in new[] { 0m, 0.0000000000000001m, 0.00000000000000001m, IObservationValue.MaxAmount })
        {
            var amount = new Amount(value);
            Assert.Equal(value, AmountToDecimalConverter.ConvertTo(amount));
            Assert.Equal(amount, AmountToDecimalConverter.ConvertFrom(value));
        }
    }

    [Fact]
    public void CompiledModelsCanRoundTripTheDefaultIdentifiers()
    {
        var observations = ObservationIdToInt64Converter.WithZeroSentinel;
        var measures = MeasureIdToInt64Converter.WithZeroSentinel;

        Assert.Equal(0L, observations.ConvertToProvider(default(ObservationId)));
        Assert.Equal(default(ObservationId), observations.ConvertFromProvider(0L));
        Assert.Equal(0L, measures.ConvertToProvider(default(MeasureId)));
        Assert.Equal(default(MeasureId), measures.ConvertFromProvider(0L));
        Assert.Throws<InvalidOperationException>(() => observations.ConvertFromProvider(-1L));
        Assert.Throws<InvalidOperationException>(() => measures.ConvertFromProvider(1L));
    }

    [Fact]
    public void DefaultConvertersRejectZeroIdentifiers()
    {
        Assert.Throws<InvalidOperationException>(() => ObservationIdToInt64Converter.Default.ConvertFromProvider(0L));
        Assert.Throws<InvalidOperationException>(() => MeasureIdToInt64Converter.Default.ConvertFromProvider(0L));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData((long)ObservationId.MaxIdValue + 1)]
    public void RejectsInvalidObservationIds(long value)
    {
        Assert.Throws<InvalidOperationException>(() => ObservationIdToInt64Converter.ConvertFrom(value));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData((long)MeasureId.MinIdValue - 1)]
    [InlineData((long)MeasureId.MaxIdValue + 1)]
    public void RejectsInvalidMeasureIds(long value)
    {
        Assert.Throws<InvalidOperationException>(() => MeasureIdToInt64Converter.ConvertFrom(value));
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData((long)Count.MaxValue + 1)]
    public void RejectsInvalidCounts(long value)
    {
        Assert.Throws<InvalidOperationException>(() => CountToInt64Converter.ConvertFrom(value));
    }

    [Fact]
    public void RejectsInvalidAmounts()
    {
        Assert.Throws<InvalidOperationException>(() => AmountToDecimalConverter.ConvertFrom(-0.01m));
        Assert.Throws<InvalidOperationException>(() => AmountToDecimalConverter.ConvertFrom(1_000_000_000_000m));
    }
}

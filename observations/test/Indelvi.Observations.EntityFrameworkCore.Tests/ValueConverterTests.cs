// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore.Tests;

public sealed class ValueConverterTests
{
    [Fact]
    public void BinaryChoicesUseBothBooleanValues()
    {
        var binary = BinaryToBooleanConverter.Default;
        var answer = YesNoToBooleanConverter.Default;

        Assert.Equal(false, binary.ConvertToProvider(Binary.False));
        Assert.Equal(true, binary.ConvertToProvider(Binary.True));
        Assert.Equal(Binary.False, binary.ConvertFromProvider(false));
        Assert.Equal(Binary.True, binary.ConvertFromProvider(true));
        Assert.Equal(false, answer.ConvertToProvider(YesNo.No));
        Assert.Equal(true, answer.ConvertToProvider(YesNo.Yes));
        Assert.Equal(YesNo.No, answer.ConvertFromProvider(false));
        Assert.Equal(YesNo.Yes, answer.ConvertFromProvider(true));
    }

    [Fact]
    public void RatingsKeepTheirStoredCodes()
    {
        AssertCode(BehaviorFrequencyToByteConverter.Default, BehaviorFrequency.Never, 0);
        AssertCode(BehaviorFrequencyToByteConverter.Default, BehaviorFrequency.Emerging, 10);
        AssertCode(BehaviorFrequencyToByteConverter.Default, BehaviorFrequency.Developing, 50);
        AssertCode(BehaviorFrequencyToByteConverter.Default, BehaviorFrequency.Achieved, 90);
        AssertCode(SpeechClarityToByteConverter.Default, SpeechClarity.Unclear, 10);
        AssertCode(SpeechClarityToByteConverter.Default, SpeechClarity.Developing, 50);
        AssertCode(SpeechClarityToByteConverter.Default, SpeechClarity.Clear, 90);
        AssertCode(CompletenessToByteConverter.Default, Completeness.Partial, 10);
        AssertCode(CompletenessToByteConverter.Default, Completeness.Developing, 50);
        AssertCode(CompletenessToByteConverter.Default, Completeness.Complete, 90);

        static void AssertCode<T>(ValueConverter<T, byte> converter, T rating, byte code)
        {
            Assert.Equal(code, converter.ConvertToProvider(rating));
            Assert.Equal(rating, converter.ConvertFromProvider(code));
        }
    }

    [Fact]
    public void RejectsUninitializedValuesInsteadOfStoringAnAnswerOrCode()
    {
        _ = Assert.Throws<InvalidOperationException>(() => YesNoToBooleanConverter.ConvertTo(default));
        _ = Assert.Throws<InvalidOperationException>(() => SpeechClarityToByteConverter.ConvertTo(default));
        _ = Assert.Throws<InvalidOperationException>(() => CompletenessToByteConverter.ConvertTo(default));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(51)]
    [InlineData(byte.MaxValue)]
    public void RejectsUnknownRatingCodes(byte code)
    {
        _ = Assert.Throws<InvalidOperationException>(() => BehaviorFrequencyToByteConverter.ConvertFrom(code));
        _ = Assert.Throws<InvalidOperationException>(() => SpeechClarityToByteConverter.ConvertFrom(code));
        _ = Assert.Throws<InvalidOperationException>(() => CompletenessToByteConverter.ConvertFrom(code));
    }

    [Fact]
    public void OnlyFrequencyAcceptsZeroAsARating()
    {
        Assert.Equal(BehaviorFrequency.Never, BehaviorFrequencyToByteConverter.ConvertFrom(0));
        _ = Assert.Throws<InvalidOperationException>(() => SpeechClarityToByteConverter.ConvertFrom(0));
        _ = Assert.Throws<InvalidOperationException>(() => CompletenessToByteConverter.ConvertFrom(0));
    }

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
    [InlineData((long)Count.MaxCountValue)]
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
    public void AmountColumnsHoldTheLargestAmountByDefault()
    {
        // Without a hint, SQL Server uses decimal(18,2) and rounds without a warning.
        var hints = AmountToDecimalConverter.Default.MappingHints;
        Assert.Equal(28, hints?.Precision);
        Assert.Equal(16, hints?.Scale);

        var digits = IObservationValue.MaxAmount.ToString(CultureInfo.InvariantCulture).Split('.');
        Assert.Equal(12, digits[0].Length);
        Assert.Equal(16, digits[1].Length);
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
        _ = Assert.Throws<InvalidOperationException>(() => observations.ConvertFromProvider(-1L));
        _ = Assert.Throws<InvalidOperationException>(() => measures.ConvertFromProvider(-1L));
        _ = Assert.Throws<InvalidOperationException>(() => measures.ConvertFromProvider(1L));
    }

    [Fact]
    public void DefaultConvertersWriteUninitializedIdentifiersAsZeroButRejectZeroOnRead()
    {
        Assert.Equal(0L, ObservationIdToInt64Converter.Default.ConvertToProvider(default(ObservationId)));
        Assert.Equal(0L, MeasureIdToInt64Converter.Default.ConvertToProvider(default(MeasureId)));
        _ = Assert.Throws<InvalidOperationException>(() => ObservationIdToInt64Converter.Default.ConvertFromProvider(0L));
        _ = Assert.Throws<InvalidOperationException>(() => MeasureIdToInt64Converter.Default.ConvertFromProvider(0L));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData((long)ObservationId.MaxIdValue + 1)]
    public void RejectsInvalidObservationIds(long value)
    {
        _ = Assert.Throws<InvalidOperationException>(() => ObservationIdToInt64Converter.ConvertFrom(value));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData((long)MeasureId.MinIdValue - 1)]
    [InlineData((long)MeasureId.MaxIdValue + 1)]
    public void RejectsInvalidMeasureIds(long value)
    {
        _ = Assert.Throws<InvalidOperationException>(() => MeasureIdToInt64Converter.ConvertFrom(value));
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData((long)Count.MaxCountValue + 1)]
    public void RejectsInvalidCounts(long value)
    {
        _ = Assert.Throws<InvalidOperationException>(() => CountToInt64Converter.ConvertFrom(value));
    }

    [Fact]
    public void RejectsInvalidAmounts()
    {
        _ = Assert.Throws<InvalidOperationException>(() => AmountToDecimalConverter.ConvertFrom(-0.01m));
        _ = Assert.Throws<InvalidOperationException>(() => AmountToDecimalConverter.ConvertFrom(1_000_000_000_000m));
    }
}

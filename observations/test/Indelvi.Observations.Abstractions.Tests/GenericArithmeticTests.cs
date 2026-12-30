// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Numerics;

namespace Indelvi.Observations;

public sealed class GenericArithmeticTests
{
    [Fact]
    public void CountPreservesItsRangeThroughGenericOperators()
    {
        var one = new Count(1u);
        var large = new Count(1UL << 32);
        Assert.Equal(Count.Zero, Subtract(one, one));
        Assert.Equal(Count.MaxValue, Add(Subtract(Count.MaxValue, one), one));
        Assert.Equal(new Count(3u), Divide(new Count(7u), new Count(2u)));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Add(Count.MaxValue, one));
        _ = Assert.Throws<OverflowException>(() => Subtract(Count.Zero, one));
        _ = Assert.Throws<OverflowException>(() => Multiply(large, large));
        _ = Assert.Throws<DivideByZeroException>(() => Divide(one, Count.Zero));
    }

    [Fact]
    public void NegatingACountOfZeroReturnsZero()
    {
        Assert.Equal(Count.Zero, -Count.Zero);
        Assert.Equal(Count.Zero, Negate(Count.Zero));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(Count.MaxCountValue)]
    public void NegatingAPositiveCountOverflows(ulong value)
    {
        var count = new Count(value);
        _ = Assert.Throws<OverflowException>(() => -count);
        _ = Assert.Throws<OverflowException>(() => Negate(count));
    }

    [Fact]
    public void DecimalOperatorsRespectTheScaleAndRangeOfEachValue()
    {
        var half = new SignedRatio(0.5m);
        var whole = Add(half, half);
        var hundred = whole.ToPercent();
        Assert.Equal(new SignedRatio(1m), whole);
        Assert.Equal(new Percent(100m), hundred);
        Assert.Equal(new SignedRatio(-1m), Negate(whole));
        Assert.Equal(new Percent(-100m), Negate(hundred));
        Assert.Equal(half.ToPercent(), Divide(hundred, new Percent(2m)));
        Assert.Equal(new Amount(1m), Multiply(new Amount(0.5m), new Amount(2m)));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Add(whole, half));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Subtract(Negate(hundred), new Percent(1m)));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Subtract(Amount.Zero, new Amount(1m)));
        _ = Assert.Throws<DivideByZeroException>(() => Divide(half, SignedRatio.Zero));
    }

    private static T Add<T>(T left, T right) where T : IAdditionOperators<T, T, T>
    {
        return left + right;
    }

    private static T Subtract<T>(T left, T right) where T : ISubtractionOperators<T, T, T>
    {
        return left - right;
    }

    private static T Multiply<T>(T left, T right) where T : IMultiplyOperators<T, T, T>
    {
        return left * right;
    }

    private static T Divide<T>(T left, T right) where T : IDivisionOperators<T, T, T>
    {
        return left / right;
    }

    private static T Negate<T>(T value) where T : IUnaryNegationOperators<T, T>
    {
        return -value;
    }
}

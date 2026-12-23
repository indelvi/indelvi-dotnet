// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

public sealed class IdentifierConversionTests
{
    // If two kinds of identifier converted to a number implicitly, C# would compare one with the other.
    [Fact]
    public void NoIdentifier_ConvertsImplicitly()
    {
        AssertNoImplicitConversion<MeasureId>();
        AssertNoImplicitConversion<ObservationId>();
        AssertNoImplicitConversion<PredecessorId>();
    }

    [Theory]
    [InlineData(100000000001)]
    [InlineData(999999999999)]
    public void ACast_GivesTheNumber(long value)
    {
        Assert.Equal(value, (long)MeasureId.FromInt64(value));
        Assert.Equal((ulong)value, (ulong)MeasureId.FromInt64(value));
        Assert.Equal(value, (long)ObservationId.FromInt64(value));
        Assert.Equal((ulong)value, (ulong)ObservationId.FromInt64(value));
        Assert.Equal(value, (long)PredecessorId.FromInt64(value));
        Assert.Equal((ulong)value, (ulong)PredecessorId.FromInt64(value));
    }

    // EF Core converts the default identifier when it generates a compiled model.
    [Fact]
    public void ACastOfAnUninitializedIdentifierToInt64_GivesZero()
    {
        Assert.Equal(0, (long)default(MeasureId));
        Assert.Equal(0, (long)default(ObservationId));
        Assert.Equal(0, (long)default(PredecessorId));
    }

    private static void AssertNoImplicitConversion<TId>() where TId : struct
    {
        Assert.DoesNotContain(typeof(TId).GetMethods(), static method => method.Name == "op_Implicit");
    }
}

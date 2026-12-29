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

    [Fact]
    public void UnsignedConversionsRespectEachIdentifierRange()
    {
        CheckRange(MeasureId.MinIdValue, MeasureId.MaxIdValue,
            MeasureId.FromUInt64, MeasureId.TryFromUInt64, static id => id.ToUInt64());
        CheckRange(ObservationId.MinIdValue, ObservationId.MaxIdValue,
            ObservationId.FromUInt64, ObservationId.TryFromUInt64, static id => id.ToUInt64());
        CheckRange(PredecessorId.MinIdValue, PredecessorId.MaxIdValue,
            PredecessorId.FromUInt64, PredecessorId.TryFromUInt64, static id => id.ToUInt64());
    }

    private delegate bool TryFromUInt64<TId>(ulong value, out TId id);

    private static void CheckRange<TId>(
        ulong min, ulong max, Func<ulong, TId> from, TryFromUInt64<TId> tryFrom, Func<TId, ulong> to)
        where TId : struct
    {
        Assert.Equal(0UL, to(default));
        foreach (var value in new[] { min, max })
        {
            Assert.True(tryFrom(value, out var id));
            Assert.Equal(from(value), id);
            Assert.Equal(value, to(id));
        }

        foreach (var value in new[] { min - 1, max + 1, ulong.MaxValue })
        {
            Assert.False(tryFrom(value, out var id));
            Assert.Equal(default, id);
            _ = Assert.Throws<ArgumentOutOfRangeException>("value", () => from(value));
        }
    }

    private static void AssertNoImplicitConversion<TId>() where TId : struct
    {
        Assert.DoesNotContain(typeof(TId).GetMethods(), static method => method.Name == "op_Implicit");
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Values.Primitives.Hashing;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

public sealed class ValueRepresentationTests
{
    [Fact]
    public void RepeatableHash_IgnoresDecimalScaleAndSignOfZero()
    {
        AssertSameHash(Proportion.One, new Proportion(1m));
        AssertSameHash(new Amount(0.5m), new Amount(0.50m));
        AssertSameHash(new SignedRatio(-0.125m), new SignedRatio(-0.12500m));
        AssertSameHash(new Amount(0.000000000000000000000000001m), new Amount(0.0000000000000000000000000010m));
        AssertSameHash(Amount.Zero, new Amount(new decimal(0, 0, 0, true, 28)));
    }

    [Fact]
    public void RepeatableHash_IgnoresSignOfZeroInGroundPoint()
    {
        var origin = new GroundPoint(0, 0, Length.Zero);
        AssertSameHash(origin, new GroundPoint(-0.0, 0, Length.Zero));
        AssertSameHash(origin, new GroundPoint(0, -0.0, Length.Zero));
        AssertSameHash(origin, new GroundPoint(0, 0, Length.FromMetres(-0.0)));
    }

    [Fact]
    public void Serialize_RejectsInvalidDefaults()
    {
        AssertInvalidDefault<Completeness>();
        AssertInvalidDefault<SpeechClarity>();
        AssertInvalidDefault<ObservationId>();
        AssertInvalidDefault<MeasureId>();
        AssertInvalidDefault<PredecessorId>();
        AssertInvalidDefault<YesNo>();
        AssertInvalidDefault<YesNoUnsure>();
        AssertInvalidDefault<MeasurementLevel>();
    }

    private static void AssertInvalidDefault<T>() where T : struct
    {
        _ = Assert.Throws<InvalidOperationException>(() => JsonSerializer.Serialize(default(T)));
    }

    private static void AssertSameHash<T>(T left, T right) where T : struct, IRepeatableHash64
    {
        Assert.Equal(left, right);
        Assert.Equal(left.GetRepeatableHashCode(), right.GetRepeatableHashCode());
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Hashing;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

public sealed class ValueRepresentationTests
{
    [Fact]
    public void InitializationCanBeCheckedBeforeFormatting()
    {
        Assert.False(default(Completeness).IsInitialized);
        Assert.False(default(MeasureId).IsInitialized);
        Assert.False(default(MeasurementLevel).IsInitialized);
        Assert.False(default(ObservationId).IsInitialized);
        Assert.False(default(PredecessorId).IsInitialized);
        Assert.False(default(SpeechClarity).IsInitialized);
        Assert.False(default(YesNo).IsInitialized);
        Assert.False(default(YesNoUnsure).IsInitialized);

        Assert.True(Completeness.Partial.IsInitialized);
        Assert.True(new MeasureId(100000000001).IsInitialized);
        Assert.True(MeasurementLevel.Ordinal.IsInitialized);
        Assert.True(new ObservationId(100000000001).IsInitialized);
        Assert.True(new PredecessorId(100000000001).IsInitialized);
        Assert.True(SpeechClarity.Clear.IsInitialized);
        Assert.True(YesNo.No.IsInitialized);
        Assert.True(YesNoUnsure.Unsure.IsInitialized);
    }

    [Fact]
    public void TryGetValueDistinguishesDefaultValuesFromInitializedValues()
    {
        Assert.False(default(MeasureId).TryGetValue(out _));
        Assert.True(new MeasureId(100000000001).TryGetValue(out var id));
        Assert.Equal(100000000001UL, id);

        Assert.False(default(SpeechClarity).TryGetValue(out _));
        Assert.True(SpeechClarity.Clear.TryGetValue(out var code));
        Assert.Equal(SpeechClarity.Clear.GetCategory(), code);

        Assert.False(default(YesNo).TryGetValue(out _));
        Assert.True(YesNo.No.TryGetValue(out var label));
        Assert.Equal((Axiotypic.AsciiString)YesNo.No, label);
    }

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
        AssertSameHash(origin, new GroundPoint(0, 0, Length.FromMeters(-0.0)));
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

    [Fact]
    public void UninitializedKeysCannotBeWritten()
    {
        // The byte converter for ratings does not support dictionary keys at all.
        AssertInvalidKey<MeasureId>();
        AssertInvalidKey<ObservationId>();
        AssertInvalidKey<PredecessorId>();
        AssertInvalidKey<MeasurementLevel>();
        AssertInvalidKey<YesNo>();
        AssertInvalidKey<YesNoUnsure>();
    }

    private static void AssertInvalidDefault<T>() where T : struct
    {
        Assert.Equal("<uninitialized>", default(T).ToString());
        Assert.Equal("<uninitialized>", new System.Text.StringBuilder().Append(default(T)).ToString());
        _ = Assert.Throws<InvalidOperationException>(() => JsonSerializer.Serialize(default(T)));
    }

    private static void AssertInvalidKey<T>() where T : struct
    {
        var dictionary = new Dictionary<T, int> { [default] = 1 };
        _ = Assert.Throws<InvalidOperationException>(() => JsonSerializer.Serialize(dictionary));
    }

    private static void AssertSameHash<T>(T left, T right) where T : struct, IRepeatableHash64
    {
        Assert.Equal(left, right);
        Assert.Equal(left.GetRepeatableHashCode(), right.GetRepeatableHashCode());
    }
}

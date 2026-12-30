// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

public sealed class ValueTextTests
{
    [Theory]
    [InlineData("G", "ordinal")]
    [InlineData("g", "ordinal")]
    [InlineData("L", "ordinal")]
    [InlineData("l", "ordinal")]
    [InlineData("u", "ORDINAL")]
    [InlineData("U", "ORDINAL")]
    public void LabelFormatsAgreeAcrossStringsCharactersAndUtf8(string format, string expected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        var level = MeasurementLevel.Ordinal;
        Assert.Equal(expected, level.ToStringInvariant(format));
        Assert.Equal("<uninitialized>", default(MeasurementLevel).ToStringInvariant(format));

        Span<char> chars = stackalloc char[expected.Length];
        Assert.True(level.TryFormatInvariant(chars, out var written, format.AsSpan()));
        Assert.Equal(expected, chars[..written]);
        chars.Clear();
        Span<char> mutableFormat = [.. format.AsSpan()];
        Assert.True(level.TryFormatInvariant(chars, out written, mutableFormat));
        Assert.Equal(expected, chars[..written]);

        Span<byte> bytes = stackalloc byte[expected.Length];
        Assert.True(level.TryFormat(bytes, out written, format, CultureInfo.InvariantCulture));
        Assert.Equal(expected, System.Text.Encoding.UTF8.GetString(bytes[..written]));
    }

    [Fact]
    public void ProviderFreeOverloadsRoundTripValues()
    {
        AssertValueText.RoundTrip(new Amount(2.5m), Amount.Parse, Amount.Parse,
            Amount.TryParse, new Amount(2.5m).TryFormat);
        AssertValueText.RoundTrip(BehaviorFrequency.Achieved, BehaviorFrequency.Parse, BehaviorFrequency.Parse,
            BehaviorFrequency.TryParse, BehaviorFrequency.Achieved.TryFormat);
        AssertValueText.RoundTrip(Binary.True, Binary.Parse, Binary.Parse,
            Binary.TryParse, Binary.True.TryFormat);
        AssertValueText.RoundTrip(Completeness.Complete, Completeness.Parse, Completeness.Parse,
            Completeness.TryParse, Completeness.Complete.TryFormat);
        AssertValueText.RoundTrip(new Count(12), Count.Parse, Count.Parse,
            Count.TryParse, new Count(12).TryFormat);
        AssertValueText.RoundTrip(new MeasureId(100000000001), MeasureId.Parse, MeasureId.Parse,
            MeasureId.TryParse, new MeasureId(100000000001).TryFormat);
        AssertValueText.RoundTrip(MeasurementLevel.Ratio, MeasurementLevel.Parse, MeasurementLevel.Parse,
            MeasurementLevel.TryParse, MeasurementLevel.Ratio.TryFormat);
        AssertValueText.RoundTrip(new ObservationId(100000000001), ObservationId.Parse, ObservationId.Parse,
            ObservationId.TryParse, new ObservationId(100000000001).TryFormat);
        AssertValueText.RoundTrip(new Percent(50m), Percent.Parse, Percent.Parse,
            Percent.TryParse, new Percent(50m).TryFormat);
        AssertValueText.RoundTrip(new PredecessorId(100000000001), PredecessorId.Parse, PredecessorId.Parse,
            PredecessorId.TryParse, new PredecessorId(100000000001).TryFormat);
        AssertValueText.RoundTrip(new Proportion(0.5m), Proportion.Parse, Proportion.Parse,
            Proportion.TryParse, new Proportion(0.5m).TryFormat);
        AssertValueText.RoundTrip(new SignedRatio(-0.5m), SignedRatio.Parse, SignedRatio.Parse,
            SignedRatio.TryParse, new SignedRatio(-0.5m).TryFormat);
        AssertValueText.RoundTrip(SpeechClarity.Clear, SpeechClarity.Parse, SpeechClarity.Parse,
            SpeechClarity.TryParse, SpeechClarity.Clear.TryFormat);
        AssertValueText.RoundTrip(YesNo.Yes, YesNo.Parse, YesNo.Parse,
            YesNo.TryParse, YesNo.Yes.TryFormat);
        AssertValueText.RoundTrip(YesNoUnsure.Unsure, YesNoUnsure.Parse, YesNoUnsure.Parse,
            YesNoUnsure.TryParse, YesNoUnsure.Unsure.TryFormat);
    }

    [Fact]
    public void TextOverloadsStillAcceptNullAndDefaultLiterals()
    {
        Assert.False(Count.TryParse(null, out _));
        Assert.False(Count.TryParse(default, out _));
#pragma warning disable CA1305 // The default literal must still select the provider-free string overload.
        _ = Assert.Throws<ArgumentNullException>(() => Count.Parse(default!));
#pragma warning restore CA1305
        Assert.False(Count.Zero.TryFormat(default, out var written));
        Assert.Equal(0, written);
    }

    [Fact]
    public void InvalidCountUsesTheSameValidationAsTheProviderOverload()
    {
        Assert.False(Count.TryParse("abc"u8, out var result));
        Assert.Equal(default, result);
        Func<ReadOnlySpan<byte>, Count> parse = Count.Parse;
        _ = Assert.Throws<FormatException>(() => parse("abc"u8));
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic;

namespace Indelvi.Observations;

public sealed class ValueConversionTests
{
    // An implicit conversion lets the compiler compare unrelated wrappers or perform arithmetic
    // on their underlying numbers, bypassing the wrapper's validation and choice of scale.
    [Fact]
    public void ExtractingARepresentationAlwaysRequiresAnExplicitConversion()
    {
        AssertExplicit<Amount, decimal>();
        AssertExplicit<BehaviorFrequency, byte>();
        AssertExplicit<Binary, bool>();
        AssertExplicit<Binary, byte>();
        AssertExplicit<Completeness, byte>();
        AssertExplicit<Count, long>();
        AssertExplicit<Count, ulong>();
        AssertExplicit<MeasurementLevel, AsciiString>();
        AssertExplicit<Percent, decimal>();
        AssertExplicit<Proportion, decimal>();
        AssertExplicit<SignedRatio, decimal>();
        AssertExplicit<SpeechClarity, byte>();
        AssertExplicit<YesNo, AsciiString>();
        AssertExplicit<YesNo, bool>();
        AssertExplicit<YesNoUnsure, AsciiString>();
    }

    private static void AssertExplicit<TValue, TRepresentation>()
    {
        var methods = typeof(TValue).GetMethods();
        Assert.DoesNotContain(methods, static method => method.Name == "op_Implicit"
            && method.GetParameters()[0].ParameterType == typeof(TValue));
        Assert.Contains(methods, static method => method.Name == "op_Explicit"
            && method.ReturnType == typeof(TRepresentation)
            && method.GetParameters()[0].ParameterType == typeof(TValue));
    }

    [Fact]
    public void SupportedImplicitInputsPreserveTheirEntireRange()
    {
        Count largest = uint.MaxValue;
        Binary no = false;
        YesNo yes = true;

        Assert.Equal(uint.MaxValue, largest.GetCount());
        Assert.Equal(Binary.False, no);
        Assert.Equal(YesNo.Yes, yes);
    }

    [Fact]
    public void NamedConversionsApplyTheScaleBeforeComparison()
    {
        var ratio = new SignedRatio(0.5m);
        var percent = new Percent(50m);
        Assert.Equal(percent, ratio.ToPercent());
        Assert.Equal(ratio, percent.ToSignedRatio());
        Assert.Equal(50m, (decimal)percent);
        Assert.Equal(0.5m, (decimal)ratio);
    }

    [Fact]
    public void CountSubtractionPreservesTheDomainAndChecksTheResult()
    {
        Count count = 1u;
        var unsigned = 2u;
        var signed = 2;
        Assert.Equal(Count.Zero, count - 1);
        _ = Assert.Throws<OverflowException>(() => count - unsigned);
        _ = Assert.Throws<OverflowException>(() => count - Count.FromValue(signed));
        Assert.Equal(-1L, (long)count - signed);
    }

    [Fact]
    public void CastsCannotExtractAnInvalidDefault()
    {
        _ = Assert.Throws<InvalidOperationException>(() => (byte)default(SpeechClarity));
        _ = Assert.Throws<InvalidOperationException>(() => (byte)default(Completeness));
        _ = Assert.Throws<InvalidOperationException>(() => (bool)default(YesNo));
        _ = Assert.Throws<InvalidOperationException>(() => (AsciiString)default(YesNo));
        _ = Assert.Throws<InvalidOperationException>(() => (AsciiString)default(YesNoUnsure));
        _ = Assert.Throws<InvalidOperationException>(() => (AsciiString)default(MeasurementLevel));
    }
}

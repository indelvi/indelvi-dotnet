// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Primitives;

namespace Indelvi.Observations;

public class YesNoValueApiTests
{
    [Fact]
    public void IsValidValue_TrueForKnown()
    {
        Assert.True(YesNo.IsValidValue((AsciiString)"yes"));
        Assert.True(YesNo.IsValidValue((AsciiString)"no"));
    }

    [Fact]
    public void IsValidValue_FalseForUnknown()
    {
        Assert.False(YesNo.IsValidValue((AsciiString)"maybe"));
    }

    [Fact]
    public void TryParse_KnownValue_True()
    {
        Assert.True(YesNo.TryParse("yes", null, out var v));
        Assert.Equal(YesNo.Yes, v);
    }

    [Fact]
    public void TryParse_UnknownValue_False()
    {
        Assert.False(YesNo.TryParse("maybe", null, out _));
    }

    [Fact]
    public void Parse_KnownValue_RoundTrips()
    {
        Assert.Equal(YesNo.No, YesNo.Parse("no", null));
    }

    [Fact]
    public void EqualityOperators_Work()
    {
        var a = YesNo.Yes;
        var b = YesNo.Yes;
        var c = YesNo.No;
        Assert.True(a == b);
        Assert.False(a == c);
        Assert.True(a != c);
    }

    [Fact]
    public void TryFormat_WritesValue()
    {
        Span<char> buffer = stackalloc char[8];
        Assert.True(YesNo.Yes.TryFormat(buffer, out var written));
        Assert.Equal("yes", new string(buffer[..written]));
    }

    [Fact]
    public void ImplicitToAsciiString_RoundTrips()
    {
        AsciiString s = YesNo.Yes;
        Assert.Equal("yes", s.ToString());
    }

    [Fact]
    public void ValueType_IsBinary()
    {
        Assert.Equal(MeasurementValueType.Binary, YesNo.Yes.ValueType);
    }

    [Fact]
    public void GetRepeatableHashCode_IsStable()
    {
        var a = YesNo.Yes;
        var b = YesNo.Yes;
        Assert.Equal(a.GetRepeatableHashCode(), b.GetRepeatableHashCode());
    }
}

public class YesNoUnsureValueApiTests
{
    [Fact]
    public void IsValidValue_TrueForKnown()
    {
        Assert.True(YesNoUnsure.IsValidValue((AsciiString)"yes"));
        Assert.True(YesNoUnsure.IsValidValue((AsciiString)"no"));
        Assert.True(YesNoUnsure.IsValidValue((AsciiString)"unsure"));
    }

    [Fact]
    public void IsValidValue_FalseForUnknown()
    {
        Assert.False(YesNoUnsure.IsValidValue((AsciiString)"maybe"));
    }

    [Fact]
    public void TryParse_KnownValue_True()
    {
        Assert.True(YesNoUnsure.TryParse("unsure", null, out var v));
        Assert.Equal(YesNoUnsure.Unsure, v);
    }

    [Fact]
    public void EqualityOperators_Work()
    {
        var a = YesNoUnsure.Yes;
        var b = YesNoUnsure.Yes;
        var c = YesNoUnsure.Unsure;
        Assert.True(a == b);
        Assert.False(a == c);
        Assert.True(a != c);
    }

    [Fact]
    public void TryFormat_WritesValue()
    {
        Span<char> buffer = stackalloc char[16];
        Assert.True(YesNoUnsure.Unsure.TryFormat(buffer, out var written));
        Assert.Equal("unsure", new string(buffer[..written]));
    }

    [Fact]
    public void ImplicitToAsciiString_RoundTrips()
    {
        AsciiString s = YesNoUnsure.Unsure;
        Assert.Equal("unsure", s.ToString());
    }
}

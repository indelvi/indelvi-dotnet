// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Primitives;

namespace Indelvi.Language;

public class SignModalityTests
{
    public static TheoryData<SignModality, string> KnownModalities { get; } = new()
    {
        { SignModality.Pictured, "pictured" },
        { SignModality.Spoken, "spoken" },
        { SignModality.Gestured, "gestured" },
        { SignModality.Written, "written" },
    };

    [Theory]
    [MemberData(nameof(KnownModalities))]
    public void ToString_ReturnsCanonicalValue(SignModality modality, string expected)
    {
        Assert.Equal(expected, modality.ToString());
    }

    [Theory]
    [MemberData(nameof(KnownModalities))]
    public void Parse_ReturnsKnownModality(SignModality modality, string value)
    {
        Assert.Equal(modality, SignModality.Parse(value, CultureInfo.InvariantCulture));
    }

    [Theory]
    [MemberData(nameof(KnownModalities))]
    public void SerializeDeserialize(SignModality modality, string _)
    {
        AssertJson.Roundtrip(modality);
    }

    [Theory]
    [InlineData("Pictured")]
    [InlineData("PICTURED")]
    [InlineData("unknown")]
    [InlineData("")]
    public void Parse_RejectsInvalidValues(string value)
    {
        _ = Assert.Throws<FormatException>(() => SignModality.Parse(value, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void All_ContainsAllKnownModalities()
    {
        Assert.Contains(SignModality.Pictured, SignModality.All);
        Assert.Contains(SignModality.Spoken, SignModality.All);
        Assert.Contains(SignModality.Gestured, SignModality.All);
        Assert.Contains(SignModality.Written, SignModality.All);
        Assert.Equal(4, SignModality.All.Count);
    }

    [Fact]
    public void IsValidValue_TrueForKnown()
    {
        Assert.True(SignModality.IsValidValue((AsciiString)"pictured"));
    }

    [Fact]
    public void IsValidValue_FalseForUnknown()
    {
        Assert.False(SignModality.IsValidValue((AsciiString)"unknown"));
    }

    [Fact]
    public void StringConstructor_RoundTrips()
    {
        var s = new SignModality("spoken");
        Assert.Equal("spoken", s.ToString());
    }

    [Fact]
    public void StringConstructor_InvalidThrows()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SignModality("unknown"));
    }

    [Fact]
    public void ImplicitToAsciiString_RoundTrips()
    {
        AsciiString s = SignModality.Pictured;
        Assert.Equal("pictured", s.ToString());
    }

    [Fact]
    public void TryParse_KnownValue_True()
    {
        Assert.True(SignModality.TryParse("written", null, out var s));
        Assert.Equal(SignModality.Written, s);
    }

    [Fact]
    public void TryParse_UnknownValue_False()
    {
        Assert.False(SignModality.TryParse("unknown", null, out _));
    }

    [Fact]
    public void Parse_Span_Succeeds()
    {
        var s = SignModality.Parse("written".AsSpan(), null);
        Assert.Equal(SignModality.Written, s);
    }

    [Fact]
    public void EqualityOperators_Work()
    {
        var a = SignModality.Pictured;
        var b = SignModality.Pictured;
        var c = SignModality.Spoken;
        Assert.True(a == b);
        Assert.False(a == c);
        Assert.True(a != c);
    }

    [Fact]
    public void TryFormat_WritesValue()
    {
        Span<char> buffer = stackalloc char[32];
        Assert.True(SignModality.Pictured.TryFormat(buffer, out var written));
        Assert.Equal("pictured", new string(buffer[..written]));
    }
}

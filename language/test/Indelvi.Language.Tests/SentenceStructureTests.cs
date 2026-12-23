// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Primitives;

namespace Indelvi.Language;

public class SentenceStructureTests
{
    [Theory]
    [MemberData(nameof(Tags))]
    public void Parse_valid_tags(string tagStr)
    {
        var tag = SentenceStructure.ParseInvariant(tagStr);
        Assert.NotEqual(default, tag);
    }

    [Theory]
    [MemberData(nameof(Tags))]
    public void Serialize_deserialize(string tagStr)
    {
        var tag = SentenceStructure.ParseInvariant(tagStr);
        AssertJson.Roundtrip(tag);
    }

    [Fact]
    public void All_HasEveryLabelInOrder()
    {
        Assert.Equal(Tags.Select(row => row.Data), SentenceStructure.All.Select(tag => tag.ToString()));
    }

    // Applications store these labels, so none may change.
    public static readonly TheoryData<string> Tags =
    [
        "simple",
        "compound",
        "complex",
        "compound-complex",
    ];

    [Fact]
    public void IsValidValue_TrueForKnown()
    {
        Assert.True(SentenceStructure.IsValidValue((AsciiString)"simple"));
    }

    [Fact]
    public void IsValidValue_FalseForUnknown()
    {
        Assert.False(SentenceStructure.IsValidValue((AsciiString)"unknown"));
    }

    [Fact]
    public void StringConstructor_RoundTrips()
    {
        var s = new SentenceStructure("simple");
        Assert.Equal("simple", s.ToString());
    }

    [Fact]
    public void StringConstructor_InvalidThrows()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SentenceStructure("unknown"));
    }

    [Fact]
    public void ExplicitFromString_Succeeds()
    {
        var s = (SentenceStructure)"compound";
        Assert.Equal(SentenceStructure.Compound, s);
    }

    [Fact]
    public void ImplicitToAsciiString_RoundTrips()
    {
        AsciiString s = SentenceStructure.Simple;
        Assert.Equal("simple", s.ToString());
    }

    [Fact]
    public void TryParse_KnownValue_True()
    {
        Assert.True(SentenceStructure.TryParse("simple", null, out var s));
        Assert.Equal(SentenceStructure.Simple, s);
    }

    [Fact]
    public void TryParse_UnknownValue_False()
    {
        Assert.False(SentenceStructure.TryParse("unknown", null, out _));
    }

    [Fact]
    public void Parse_Span_Succeeds()
    {
        var s = SentenceStructure.Parse("complex".AsSpan(), null);
        Assert.Equal(SentenceStructure.Complex, s);
    }

    [Fact]
    public void EqualityOperators_Work()
    {
        var a = SentenceStructure.Simple;
        var b = SentenceStructure.Simple;
        var c = SentenceStructure.Compound;
        Assert.True(a == b);
        Assert.False(a == c);
        Assert.True(a != c);
    }

    [Fact]
    public void TryFormat_WritesValue()
    {
        Span<char> buffer = stackalloc char[32];
        Assert.True(SentenceStructure.Compound.TryFormat(buffer, out var written));
        Assert.Equal("compound", new string(buffer[..written]));
    }
}

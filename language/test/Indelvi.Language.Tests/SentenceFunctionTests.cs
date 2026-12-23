// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Primitives;

namespace Indelvi.Language;

public class SentenceFunctionTests
{
    [Theory]
    [MemberData(nameof(Tags))]
    public void Parse_valid_tags(string tagStr)
    {
        var tag = SentenceFunction.ParseInvariant(tagStr);
        Assert.NotEqual(default, tag);
    }

    [Theory]
    [MemberData(nameof(Tags))]
    public void Serialize_deserialize(string tagStr)
    {
        var tag = SentenceFunction.ParseInvariant(tagStr);
        AssertJson.Roundtrip(tag);
    }

    [Fact]
    public void All_HasEveryLabelInOrder()
    {
        Assert.Equal(Tags.Select(row => row.Data), SentenceFunction.All.Select(tag => tag.ToString()));
    }

    // Applications store these labels, so none may change.
    public static readonly TheoryData<string> Tags =
    [
        "declarative",
        "interrogative",
        "imperative",
        "exclamatory",
    ];

    [Fact]
    public void IsValidValue_TrueForKnown()
    {
        Assert.True(SentenceFunction.IsValidValue((AsciiString)"declarative"));
    }

    [Fact]
    public void IsValidValue_FalseForUnknown()
    {
        Assert.False(SentenceFunction.IsValidValue((AsciiString)"unknown-fn"));
    }

    [Fact]
    public void IsValidValue_FalseForEmpty()
    {
        Assert.False(SentenceFunction.IsValidValue(default));
    }

    [Fact]
    public void StringConstructor_RoundTrips()
    {
        var fn = new SentenceFunction("declarative");
        Assert.Equal("declarative", fn.ToString());
    }

    [Fact]
    public void StringConstructor_InvalidThrows()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new SentenceFunction("unknown-fn"));
    }

    [Fact]
    public void ExplicitFromString_Succeeds()
    {
        var fn = (SentenceFunction)"declarative";
        Assert.Equal(SentenceFunction.Declarative, fn);
    }

    [Fact]
    public void ImplicitToAsciiString_RoundTrips()
    {
        AsciiString s = SentenceFunction.Declarative;
        Assert.Equal("declarative", s.ToString());
    }

    [Fact]
    public void TryParse_KnownValue_True()
    {
        Assert.True(SentenceFunction.TryParse("declarative", null, out var fn));
        Assert.Equal(SentenceFunction.Declarative, fn);
    }

    [Fact]
    public void TryParse_UnknownValue_False()
    {
        Assert.False(SentenceFunction.TryParse("unknown-fn", null, out _));
    }

    [Fact]
    public void Parse_Span_Succeeds()
    {
        var fn = SentenceFunction.Parse("declarative".AsSpan(), null);
        Assert.Equal(SentenceFunction.Declarative, fn);
    }

    [Fact]
    public void EqualityOperators_Work()
    {
        var a = SentenceFunction.Declarative;
        var b = SentenceFunction.Declarative;
        var c = SentenceFunction.Interrogative;
        Assert.True(a == b);
        Assert.False(a == c);
        Assert.True(a != c);
    }

    [Fact]
    public void ToString_ReturnsLabel()
    {
        Assert.Equal("interrogative", SentenceFunction.Interrogative.ToString());
    }

    [Fact]
    public void TryFormat_WritesValue()
    {
        Span<char> buffer = stackalloc char[32];
        Assert.True(SentenceFunction.Imperative.TryFormat(buffer, out var written));
        Assert.Equal("imperative", new string(buffer[..written]));
    }
}

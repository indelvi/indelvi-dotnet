// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Values.Primitives;

namespace Indelvi.Language;

public sealed class WordMeaningIdTests
{
    [Fact]
    public void SerializesToNumber()
    {
        var value = (WordMeaningId)258089004501;
        var json = JsonSerializer.Serialize(value);
        Assert.Equal(value.ToStringInvariant(), json);
    }

    [Fact]
    public void GetRandomId_ReturnsValidValue()
    {
        for (var i = 0; i < 1000; i++)
        {
            var id = WordMeaningId.GetRandomId();
            Assert.True(WordMeaningId.IsValidValue((long)id));
        }
    }

    [Fact]
    public void ToInt64_round_trips_via_FromInt64()
    {
        var id = WordMeaningId.FromUInt64(258089004501ul);
        var i = id.ToInt64();
        Assert.Equal(id, WordMeaningId.FromInt64(i));
    }

    [Fact]
    public void ToUInt64_round_trips_via_FromUInt64()
    {
        var id = WordMeaningId.FromUInt64(258089004501ul);
        var u = id.ToUInt64();
        Assert.Equal(id, WordMeaningId.FromUInt64(u));
    }

    [Fact]
    public void FromUInt64_throws_for_out_of_range_value()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => WordMeaningId.FromUInt64(1ul));
    }

    // Applications store these identifiers, so the hashed bytes must not change:
    // [label, UTF-8][part of speech, ASCII][treebank tag, ASCII].
    [Theory]
    [InlineData("run", "VERB", "VB", 775513550752ul)]
    [InlineData("run", "NOUN", "NN", 529049257577ul)]
    [InlineData("run", "VERB", null, 334926270592ul)]
    public void FromWordMeaning_produces_platform_pinned_id(
        string label,
        string pos,
        string? altPos,
        ulong expectedId)
    {
        var actual = WordMeaningId.FromWordMeaning(
            label.AsSpan(),
            (AsciiString)pos,
            altPos is null ? null : (AsciiString)altPos);

        Assert.Equal(expectedId, actual.ToUInt64());
    }

    // The hashed bytes have no separators, so these two meanings share an identifier. Adding separators would
    // change every stored identifier.
    [Fact]
    public void FromWordMeaning_tuples_with_aligned_concat_produce_identical_ids()
    {
        var a = WordMeaningId.FromWordMeaning("ab".AsSpan(), (AsciiString)"cd", null);
        var b = WordMeaningId.FromWordMeaning("abc".AsSpan(), (AsciiString)"d", null);
        Assert.Equal(a, b);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void FromWordMeaning_refuses_a_blank_label(string label)
    {
        Assert.Equal("label", Assert.Throws<ArgumentOutOfRangeException>(
            () => WordMeaningId.FromWordMeaning(label, (AsciiString)"VERB", null)).ParamName);
    }
}

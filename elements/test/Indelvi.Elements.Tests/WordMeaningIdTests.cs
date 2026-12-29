// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic;

namespace Indelvi.Elements;

public sealed class WordMeaningIdTests
{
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

    [Fact]
    public void FromWordMeaning_OmittingTheTreebankTagIsTheSameAsPassingNull()
    {
        var pos = (AsciiString)"VERB";

        Assert.Equal(WordMeaningId.FromWordMeaning("run", pos, null), WordMeaningId.FromWordMeaning("run", pos));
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

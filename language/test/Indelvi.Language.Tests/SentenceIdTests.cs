// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Globalization;

namespace Indelvi.Language;

public sealed class SentenceIdTests
{
    // Applications store these identifiers, so the hashed bytes must not change:
    // [meaning, decimal digits][language in its standard form, ASCII][sentence, UTF-8].
    [Theory]
    [InlineData(100000000001ul, "en-GB", "The cat sat on the mat.", 142127808821ul)]
    [InlineData(500000000042ul, "es-ES", "El gato se sentó en la alfombra.", 849164640725ul)]
    public void FromSentence_produces_platform_pinned_id(
        ulong meaningIdValue,
        string languageTag,
        string sentence,
        ulong expectedId)
    {
        var meaning = (SentenceMeaningId)meaningIdValue;
        var language = LanguageTag.FromString(languageTag);

        var actual = SentenceId.FromSentence(meaning, language, sentence.AsSpan());

        Assert.Equal(expectedId, actual.ToUInt64());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void FromSentence_refuses_a_blank_sentence(string sentence)
    {
        Assert.Equal("sentence", Assert.Throws<ArgumentOutOfRangeException>(
            () => SentenceId.FromSentence(new SentenceMeaningId(100000000001ul), LanguageTag.EnglishUk, sentence))
            .ParamName);
    }

    [Fact]
    public void FromSentence_refuses_an_uninitialized_argument()
    {
        Assert.Equal("meaningId", Assert.Throws<ArgumentOutOfRangeException>(
            () => SentenceId.FromSentence(default, LanguageTag.EnglishUk, "Run.")).ParamName);
        Assert.Equal("language", Assert.Throws<ArgumentOutOfRangeException>(
            () => SentenceId.FromSentence(new SentenceMeaningId(100000000001ul), default, "Run.")).ParamName);
    }

    // Applications store the identifiers of tags in the standard form, so they must not change. The same tag in
    // another case is equal, so it gives the same identifier. In the standard form a region is in uppercase and a
    // script starts with a capital, but not at the start of a tag or after a part of one letter.
    [Theory]
    [InlineData("en", "EN", 175754782316ul)]
    [InlineData("en-GB", "en-gb", 541315161476ul)]
    [InlineData("en-GB", "EN-gB", 541315161476ul)]
    [InlineData("zh-Hant-TW", "ZH-hANT-tw", 195793726440ul)]
    [InlineData("de-CH-1996", "de-ch-1996", 472554632745ul)]
    [InlineData("en-CA-x-ca", "en-ca-X-CA", 257872351642ul)]
    [InlineData("az-Latn-x-latn", "AZ-LATN-X-LATN", 148820402760ul)]
    [InlineData("x-private", "X-Private", 516981009141ul)]
    public void FromSentence_ignores_the_case_of_the_language_tag(string standard, string other, ulong expectedId)
    {
        var meaning = new SentenceMeaningId(100000000001ul);
        var tag = LanguageTag.FromString(other);

        Assert.Equal(LanguageTag.FromString(standard), tag);
        Assert.Equal(expectedId, SentenceId.FromSentence(meaning, LanguageTag.FromString(standard), "Run.").ToUInt64());
        Assert.Equal(expectedId, SentenceId.FromSentence(meaning, tag, "Run.").ToUInt64());
    }

    // The longest tag and the longest number of a meaning must fit in the buffer that holds both.
    [Fact]
    public void FromSentence_accepts_the_longest_language_tag()
    {
        var tag = LanguageTag.FromString("eng-GB-x-abcdefgh-abcdefgh-abcdefgh");
        Assert.Equal(LanguageTag.MaxLength, tag.ToString().Length);

        var id = SentenceId.FromSentence(new SentenceMeaningId(LanguageIds.MaxIdValue), tag, "Run.");

        Assert.True(SentenceId.IsValidValue(id.ToUInt64()));
    }

    // The hashed bytes have no separators, so these two sentences share an identifier. Adding separators would
    // change every stored identifier.
    [Fact]
    public void FromSentence_joins_the_language_and_sentence_without_a_separator()
    {
        var meaning = new SentenceMeaningId(100000000001ul);

        Assert.Equal(
            SentenceId.FromSentence(meaning, LanguageTag.FromString("en"), "a cat"),
            SentenceId.FromSentence(meaning, LanguageTag.FromString("ena"), " cat"));
    }
}

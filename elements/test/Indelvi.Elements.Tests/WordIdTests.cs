// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using Axiotypic.Globalization;

namespace Indelvi.Elements;

public sealed class WordIdTests
{
    // Applications store these identifiers, so the hashed bytes must not change:
    // [meaning, 8 bytes little-endian][word, UTF-8][language in its standard form, ASCII].
    [Theory]
    [InlineData(100000000001ul, "run", "en-GB", 472822766454ul)]
    [InlineData(334926270592ul, "run", "en-GB", 819665079228ul)]
    [InlineData(500000000042ul, "correr", "es-ES", 297543461288ul)]
    public void FromWord_produces_platform_pinned_id(
        ulong meaningIdValue,
        string word,
        string languageTag,
        ulong expectedId)
    {
        var meaning = (WordMeaningId)meaningIdValue;
        var language = LanguageTag.FromString(languageTag);

        var actual = WordId.FromWord(meaning, word.AsSpan(), language);

        Assert.Equal(expectedId, actual.ToUInt64());
    }

    // The characters are hashed as they are, so the two forms of an accented letter give different identifiers.
    [Theory]
    [InlineData("caf\u00E9", "fr", 257590206880ul)]
    [InlineData("cafe\u0301", "fr", 769363790199ul)]
    [InlineData("\u0939\u093F\u0928\u094D\u0926\u0940", "hi", 887167731881ul)]
    [InlineData("\u0E17\u0E35\u0E48", "th", 288324176168ul)]
    [InlineData("\U00020BB7", "ja", 969125481255ul)]
    public void FromWord_does_not_normalize_the_word(string word, string languageTag, ulong expectedId)
    {
        var meaning = new WordMeaningId(100000000001ul);
        var language = LanguageTag.FromString(languageTag);

        Assert.Equal(expectedId, WordId.FromWord(meaning, new WordText(word), language).ToUInt64());
        Assert.Equal(expectedId, WordId.FromWord(meaning, word, language).ToUInt64());
        Assert.Equal(expectedId, WordId.FromWord(meaning, Encoding.UTF8.GetBytes(word), language).ToUInt64());
    }

    [Theory]
    [InlineData(100000000001ul, "run", "en-GB")]
    [InlineData(500000000042ul, "correr", "es-ES")]
    [InlineData(999999999999ul, "{{ child_subject_given_name }}", "en-US")]
    public void FromWord_overloads_agree_for_platform_independent_inputs(
        ulong meaningIdValue,
        string word,
        string languageTag)
    {
        var meaning = (WordMeaningId)meaningIdValue;
        var language = LanguageTag.FromString(languageTag);

        var fromChars = WordId.FromWord(meaning, word.AsSpan(), language);
        var fromBytes = WordId.FromWord(meaning, Encoding.UTF8.GetBytes(word), language);
        var fromWordText = WordId.FromWord(meaning, new WordText(word), language);

        Assert.Equal(fromChars, fromBytes);
        Assert.Equal(fromChars, fromWordText);
        Assert.True(WordId.IsValidValue((long)fromChars));
    }

    // \u3000 is the ideographic space, three bytes of UTF-8.
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t \u3000")]
    public void FromWord_refuses_a_blank_word(string word)
    {
        var meaning = new WordMeaningId(100000000001ul);

        Assert.Equal("word", Assert.Throws<ArgumentOutOfRangeException>(
            () => WordId.FromWord(meaning, word, LanguageTag.EnglishUk)).ParamName);
        Assert.Equal("wordUtf8", Assert.Throws<ArgumentOutOfRangeException>(
            () => WordId.FromWord(meaning, Encoding.UTF8.GetBytes(word), LanguageTag.EnglishUk)).ParamName);
    }

    [Fact]
    public void FromWord_refuses_an_uninitialized_argument()
    {
        var meaning = new WordMeaningId(100000000001ul);
        var word = new WordText("run");

        Assert.Equal("meaningId", Assert.Throws<ArgumentOutOfRangeException>(
            () => WordId.FromWord(default, word, LanguageTag.EnglishUk)).ParamName);
        Assert.Equal("meaningId", Assert.Throws<ArgumentOutOfRangeException>(
            () => WordId.FromWord(default, "run"u8, LanguageTag.EnglishUk)).ParamName);
        Assert.Equal("word", Assert.Throws<ArgumentOutOfRangeException>(
            () => default(WordText).GetId(meaning, LanguageTag.EnglishUk)).ParamName);
        Assert.Equal("language", Assert.Throws<ArgumentOutOfRangeException>(
            () => word.GetId(meaning, default)).ParamName);
    }

    // The check for a blank word stops at the first character that is not a space, and a word that is not valid
    // UTF-8 is hashed as it is.
    [Theory]
    [InlineData(new byte[] { 0x20, 0x61 })]
    [InlineData(new byte[] { 0xFF })]
    [InlineData(new byte[] { 0x20, 0xE3, 0x80 })]
    public void FromWord_accepts_bytes_that_are_not_blank(byte[] word)
    {
        var id = WordId.FromWord(new WordMeaningId(100000000001ul), word, LanguageTag.EnglishUk);

        Assert.True(WordId.IsValidValue(id.ToUInt64()));
    }

    // Applications store the identifiers of tags in the standard form, so they must not change. The same tag in
    // another case is equal, so it gives the same identifier. In the standard form a region is in uppercase and a
    // script starts with a capital, but not at the start of a tag or after a part of one letter.
    [Theory]
    [InlineData("en", "EN", 639396317390ul)]
    [InlineData("en-GB", "en-gb", 472822766454ul)]
    [InlineData("en-GB", "EN-gB", 472822766454ul)]
    [InlineData("zh-Hant-TW", "ZH-hANT-tw", 995673050650ul)]
    [InlineData("de-CH-1996", "de-ch-1996", 458934944682ul)]
    [InlineData("en-CA-x-ca", "en-ca-X-CA", 338835641712ul)]
    [InlineData("az-Latn-x-latn", "AZ-LATN-X-LATN", 375085466880ul)]
    [InlineData("x-private", "X-Private", 600021115466ul)]
    public void FromWord_ignores_the_case_of_the_language_tag(string standard, string other, ulong expectedId)
    {
        var meaning = new WordMeaningId(100000000001ul);
        var tag = LanguageTag.FromString(other);

        Assert.Equal(LanguageTag.FromString(standard), tag);
        Assert.Equal(expectedId, WordId.FromWord(meaning, "run", LanguageTag.FromString(standard)).ToUInt64());
        Assert.Equal(expectedId, WordId.FromWord(meaning, "run", tag).ToUInt64());
        Assert.Equal(expectedId, WordId.FromWord(meaning, "run"u8, tag).ToUInt64());
    }

    [Fact]
    public void FromWord_distinguishes_languages()
    {
        var meaning = new WordMeaningId(100000000001ul);

        Assert.NotEqual(
            WordId.FromWord(meaning, "run", LanguageTag.English), WordId.FromWord(meaning, "run", LanguageTag.EnglishUk));
    }

    // The hashed bytes have no separators, so these two words share an identifier. Adding separators would change
    // every stored identifier.
    [Fact]
    public void FromWord_joins_the_word_and_language_without_a_separator()
    {
        var meaning = new WordMeaningId(100000000001ul);

        var cats = WordId.FromWord(meaning, "cats", LanguageTag.FromString("en"));
        var cat = WordId.FromWord(meaning, "cat", LanguageTag.FromString("sen"));

        Assert.Equal(193405285080ul, cats.ToUInt64());
        Assert.Equal(cats, cat);
    }
}

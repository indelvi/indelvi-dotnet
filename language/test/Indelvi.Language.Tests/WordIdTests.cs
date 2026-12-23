// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using Axiotypic.Globalization;

namespace Indelvi.Language;

public sealed class WordIdTests
{
    // Applications store these identifiers, so the hashed bytes must not change:
    // [meaning, 8 bytes little-endian][word, UTF-8][language, ASCII].
    [Theory]
    [InlineData(100000000001ul, "run", "en-GB", 472822766454ul)]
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

    // Language tags are equal whatever their case, but their characters are hashed as they are. Changing the case
    // before the hash would change stored identifiers.
    [Fact]
    public void FromWord_depends_on_the_case_of_the_language_tag()
    {
        var meaning = new WordMeaningId(100000000001ul);
        var upper = LanguageTag.FromString("en-GB");
        var lower = LanguageTag.FromString("en-gb");

        Assert.Equal(upper, lower);
        Assert.Equal(472822766454ul, WordId.FromWord(meaning, "run", upper).ToUInt64());
        Assert.Equal(880687743434ul, WordId.FromWord(meaning, "run", lower).ToUInt64());
        Assert.Equal(
            WordId.FromWord(meaning, "run", upper),
            WordId.FromWord(meaning, "run", LanguageTag.FromString(lower.ToStringFormatted())));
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

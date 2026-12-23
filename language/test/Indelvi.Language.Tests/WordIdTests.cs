// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using System.Text.Json;
using Axiotypic.Globalization;

namespace Indelvi.Language;

public sealed class WordIdTests
{
    [Fact]
    public void SerializesToNumber()
    {
        var value = (WordId)258089004501;
        var json = JsonSerializer.Serialize(value);
        Assert.Equal(value.ToStringInvariant(), json);
    }

    [Fact]
    public void GetRandomId_ReturnsValidValue()
    {
        for (var i = 0; i < 1000; i++)
        {
            var id = WordId.GetRandomId();
            Assert.True(WordId.IsValidValue((long)id));
        }
    }

    [Fact]
    public void FromWord_overloads_agree()
    {
        var meaning = (WordMeaningId)123456789012ul;
        var word = new WordText("run");
        var language = LanguageTag.EnglishUk;

        var fromWordText = WordId.FromWord(meaning, word, language);
        var fromChars = WordId.FromWord(meaning, word.Span, language);
        var fromBytes = WordId.FromWord(meaning, Encoding.UTF8.GetBytes("run"), language);

        Assert.Equal(fromWordText, fromChars);
        Assert.Equal(fromWordText, fromBytes);
    }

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

    [Fact]
    public void ToInt64_round_trips_via_FromInt64()
    {
        var id = WordId.FromUInt64(258089004501ul);
        var i = id.ToInt64();
        Assert.Equal(id, WordId.FromInt64(i));
    }

    [Fact]
    public void ToUInt64_round_trips_via_FromUInt64()
    {
        var id = WordId.FromUInt64(258089004501ul);
        var u = id.ToUInt64();
        Assert.Equal(id, WordId.FromUInt64(u));
    }

    [Fact]
    public void FromUInt64_throws_for_out_of_range_value()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => WordId.FromUInt64(1ul));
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

    // The bytes of a long word must not go on the stack.
    [Fact]
    public void FromWord_with_long_char_span_does_not_stack_overflow()
    {
        var meaning = (WordMeaningId)100000000042ul;
        var language = LanguageTag.EnglishUk;
        var word = new string('a', 64 * 1024);

        var id = WordId.FromWord(meaning, word.AsSpan(), language);

        Assert.True(WordId.IsValidValue((long)id));
    }

    [Fact]
    public void FromWord_with_long_byte_span_does_not_stack_overflow()
    {
        var meaning = (WordMeaningId)100000000042ul;
        var language = LanguageTag.EnglishUk;
        var wordUtf8 = new byte[64 * 1024];
        Array.Fill(wordUtf8, (byte)'a');

        var id = WordId.FromWord(meaning, wordUtf8, language);

        Assert.True(WordId.IsValidValue((long)id));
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
}

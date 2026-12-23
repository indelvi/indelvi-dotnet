// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Globalization;

namespace Indelvi.Language;

public sealed class SentenceIdTests
{
    // Applications store these identifiers, so the hashed bytes must not change:
    // [meaning, decimal digits][language, ASCII][sentence, UTF-8].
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

    // Language tags are equal whatever their case, but their characters are hashed as they are. Changing the case
    // before the hash would change stored identifiers.
    [Fact]
    public void FromSentence_depends_on_the_case_of_the_language_tag()
    {
        var meaning = new SentenceMeaningId(100000000001ul);
        var upper = LanguageTag.FromString("en-GB");
        var lower = LanguageTag.FromString("en-gb");

        Assert.Equal(upper, lower);
        Assert.Equal(541315161476ul, SentenceId.FromSentence(meaning, upper, "Run.").ToUInt64());
        Assert.Equal(408343745094ul, SentenceId.FromSentence(meaning, lower, "Run.").ToUInt64());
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

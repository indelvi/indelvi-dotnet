// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Globalization;

namespace Indelvi.Language;

public sealed class SentenceIdTests
{
    [Fact]
    public void SerializesToNumber()
    {
        var value = (SentenceId)258089004501;
        var json = JsonSerializer.Serialize(value);
        Assert.Equal(value.ToStringInvariant(), json);
    }

    [Fact]
    public void GetRandomId_ReturnsValidValue()
    {
        for (var i = 0; i < 1000; i++)
        {
            var id = SentenceId.GetRandomId();
            Assert.True(SentenceId.IsValidValue((long)id));
        }
    }

    [Fact]
    public void ToInt64_round_trips_via_FromInt64()
    {
        var id = SentenceId.FromUInt64(258089004501ul);
        var i = id.ToInt64();
        Assert.Equal(id, SentenceId.FromInt64(i));
    }

    [Fact]
    public void ToUInt64_round_trips_via_FromUInt64()
    {
        var id = SentenceId.FromUInt64(258089004501ul);
        var u = id.ToUInt64();
        Assert.Equal(id, SentenceId.FromUInt64(u));
    }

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
}

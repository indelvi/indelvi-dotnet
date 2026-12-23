// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using Axiotypic.Globalization;
using Axiotypic.Values.Primitives;

namespace Indelvi.Language;

public sealed class LanguageIdsTests
{
    // Applications store identifiers in this range, so neither limit may change.
    [Fact]
    public void Range_IsEveryTwelveDigitNumberAboveTheFirst()
    {
        Assert.Equal(100000000001ul, LanguageIds.MinIdValue);
        Assert.Equal(999999999999ul, LanguageIds.MaxIdValue);
        Assert.Equal(LanguageIds.MaxIdValue - LanguageIds.MinIdValue, LanguageIds.MaxRange);
    }

    // Text of 300 letters is hashed from the stack and text of 600 letters from a rented buffer. Applications store
    // these identifiers, so both must stay the same.
    [Theory]
    [InlineData(300, 535968763882ul, 192685659480ul, 591934613660ul, 781392106800ul)]
    [InlineData(600, 228976715024ul, 844363591123ul, 903290998140ul, 116492682412ul)]
    public void LongText_KeepsItsIdentifiers(int length, ulong word, ulong meaning, ulong sentence, ulong definition)
    {
        var text = new string('a', length);
        var bytes = Encoding.UTF8.GetBytes(text);
        var wordMeaning = new WordMeaningId(100000000001ul);
        var sentenceMeaning = new SentenceMeaningId(100000000001ul);
        var tag = (AsciiString)"NN";

        Assert.Equal(word, WordId.FromWord(wordMeaning, text, LanguageTag.EnglishUk).ToUInt64());
        Assert.Equal(word, WordId.FromWord(wordMeaning, bytes, LanguageTag.EnglishUk).ToUInt64());
        Assert.Equal(meaning, WordMeaningId.FromWordMeaning(text, (AsciiString)"NOUN", tag).ToUInt64());
        Assert.Equal(sentence, SentenceId.FromSentence(sentenceMeaning, LanguageTag.EnglishUk, text).ToUInt64());
        Assert.Equal(definition, SentenceMeaningId.FromDefinition(text).ToUInt64());
        Assert.Equal(definition, ChecklistItemId.FromReference(text).ToUInt64());
        Assert.Equal(definition, ChecklistItemId.FromReferenceUtf8(bytes).ToUInt64());
    }

    // Each accented letter is two bytes of UTF-8.
    [Fact]
    public void AccentedText_KeepsItsIdentifiers()
    {
        var word = WordId.FromWord(new WordMeaningId(100000000001ul), "été", LanguageTag.FromString("fr-FR"));

        Assert.Equal(101442852334ul, word.ToUInt64());
        Assert.Equal(849856467839ul, WordMeaningId.FromWordMeaning("été", (AsciiString)"NOUN", null).ToUInt64());
        Assert.Equal(629717997760ul, SentenceMeaningId.FromDefinition("L’été.").ToUInt64());
        Assert.Equal(343114156762ul, ChecklistItemId.FromReference("été").ToUInt64());
    }

    // On the stack, text of this length would end the process.
    [Fact]
    public void VeryLongText_IsNotHashedOnTheStack()
    {
        var text = new string('a', 10_000_000);

        Assert.Equal(825533720837ul, SentenceMeaningId.FromDefinition(text).ToUInt64());
    }
}

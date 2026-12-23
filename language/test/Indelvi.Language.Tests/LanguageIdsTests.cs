// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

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

    [Theory]
    [InlineData(LanguageIds.MinIdValue - 1, false)]
    [InlineData(LanguageIds.MinIdValue, true)]
    [InlineData(LanguageIds.MaxIdValue, true)]
    [InlineData(LanguageIds.MaxIdValue + 1, false)]
    public void EveryIdentifier_HasTheSameRange(ulong value, bool isValid)
    {
        Assert.Equal(isValid, ChecklistItemId.IsValidValue(value));
        Assert.Equal(isValid, SentenceId.IsValidValue(value));
        Assert.Equal(isValid, SentenceMeaningId.IsValidValue(value));
        Assert.Equal(isValid, TranscriptionId.IsValidValue(value));
        Assert.Equal(isValid, WordId.IsValidValue(value));
        Assert.Equal(isValid, WordMeaningId.IsValidValue(value));
    }
}

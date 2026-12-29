// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Elements;

public sealed class ValueTextTests
{
    [Fact]
    public void LabelsAcceptGeneralFormatAndKeepTheirCasingOptions()
    {
        AssertValueText.GeneralFormat(SemanticRelation.AgentAction);
        AssertValueText.GeneralFormat(SentenceFunction.Declarative);
        AssertValueText.GeneralFormat(SentenceStructure.Simple);
        AssertValueText.GeneralFormat(SignModality.Spoken);
        Assert.Equal("SIMPLE", SentenceStructure.Simple.ToStringInvariant("U"));
        _ = Assert.Throws<FormatException>(() => SentenceStructure.Simple.ToStringInvariant("X"));
    }

    [Fact]
    public void FormattingPreservesTheRequestedNumericFormatAndProvider()
    {
        var id = new WordId(100000000001);
        var format = new NumberFormatInfo { NumberGroupSeparator = "_" };
        Assert.Equal("100_000_000_001", string.Create(format, $"{id:N0}"));
        Assert.Equal("000100000000001", id.ToStringInvariant("D15"));
        Assert.Equal("<uninitialized>", default(WordId).ToStringInvariant("D15"));
        Assert.Equal("<uninitialized>", default(WordText).ToStringInvariant());
    }

    [Fact]
    public void ProviderFreeOverloadsRoundTripValues()
    {
        AssertValueText.RoundTrip(new ChecklistItemId(100000000001), ChecklistItemId.Parse, ChecklistItemId.Parse,
            ChecklistItemId.TryParse, new ChecklistItemId(100000000001).TryFormat);
        AssertValueText.RoundTrip(SemanticRelation.AgentAction, SemanticRelation.Parse, SemanticRelation.Parse,
            SemanticRelation.TryParse, SemanticRelation.AgentAction.TryFormat);
        AssertValueText.RoundTrip(SentenceFunction.Declarative, SentenceFunction.Parse, SentenceFunction.Parse,
            SentenceFunction.TryParse, SentenceFunction.Declarative.TryFormat);
        AssertValueText.RoundTrip(new SentenceId(100000000001), SentenceId.Parse, SentenceId.Parse,
            SentenceId.TryParse, new SentenceId(100000000001).TryFormat);
        AssertValueText.RoundTrip(new SentenceMeaningId(100000000001), SentenceMeaningId.Parse, SentenceMeaningId.Parse,
            SentenceMeaningId.TryParse, new SentenceMeaningId(100000000001).TryFormat);
        AssertValueText.RoundTrip(SentenceStructure.Simple, SentenceStructure.Parse, SentenceStructure.Parse,
            SentenceStructure.TryParse, SentenceStructure.Simple.TryFormat);
        AssertValueText.RoundTrip(SignModality.Spoken, SignModality.Parse, SignModality.Parse,
            SignModality.TryParse, SignModality.Spoken.TryFormat);
        AssertValueText.RoundTrip(new TranscriptionId(100000000001), TranscriptionId.Parse, TranscriptionId.Parse,
            TranscriptionId.TryParse, new TranscriptionId(100000000001).TryFormat);
        AssertValueText.RoundTrip(new WordId(100000000001), WordId.Parse, WordId.Parse,
            WordId.TryParse, new WordId(100000000001).TryFormat);
        AssertValueText.RoundTrip(new WordMeaningId(100000000001), WordMeaningId.Parse, WordMeaningId.Parse,
            WordMeaningId.TryParse, new WordMeaningId(100000000001).TryFormat);
    }

    [Fact]
    public void WordTextSpanParsingPreservesStoredCharacters()
    {
        const string stored = "e\u0301";
        Func<ReadOnlySpan<char>, WordText> parse = WordText.Parse;
        var word = parse(stored.AsSpan());
        Assert.Equal(stored, word.ToString());
        Assert.True(WordText.TryParse(stored.AsSpan(), out var parsed));
        Assert.Equal(word, parsed);
    }
}

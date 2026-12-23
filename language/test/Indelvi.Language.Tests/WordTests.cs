// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Language;

public class WordTests
{
    [Theory]
    [InlineData("television")]
    [InlineData("ball")]
    [InlineData("bat")]
    [InlineData("a")]
    public void SerializeDeserialize(string wordValue)
    {
        var word = WordText.Parse(wordValue, CultureInfo.InvariantCulture);
        AssertJson.Roundtrip(word);
    }

    [Theory]
    [InlineData("television")]
    [InlineData("ball")]
    [InlineData("bat")]
    [InlineData("Emma's")]
    [InlineData("ice-cream")]
    [InlineData("ice cream")]
    [InlineData("teachers'")]
    // An abbreviation keeps the period that closes it.
    [InlineData("Mr.")]
    [InlineData("Mrs.")]
    [InlineData("{{ child_name }}")]
    [InlineData("{{child_name}}")]
    public void ParseSucceedsIfValid(string wordValue)
    {
        _ = WordText.Parse(wordValue, CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData("-television")]
    [InlineData("television ")]
    [InlineData(" television ")]
    [InlineData(" television")]
    [InlineData("'ball")]
    [InlineData("b:at")]
    // A period is valid only at the end.
    [InlineData(".")]
    [InlineData(".Mr")]
    [InlineData("M.r")]
    [InlineData("")]
    [InlineData("{{  child_name  }}")]
    [InlineData("{{CHILD_NAME}}")]
    [InlineData("{{ child_name}}")]
    [InlineData("{{child_name }}")]
    [InlineData("{{ ab }}")]
    [InlineData("{{abc}}")]
    public void ParseFailsIfInvalid(string wordValue)
    {
        _ = Assert.Throws<FormatException>(() => WordText.Parse(wordValue, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("{{ child_name }}")]
    [InlineData("{{child_name}}")]
    public void TemplatesAreIdentifiedAsTemplates(string wordValue)
    {
        var w = WordText.Parse(wordValue, CultureInfo.InvariantCulture);
        Assert.True(w.IsTemplate);
    }

    [Theory]
    [InlineData("television")]
    [InlineData("ball")]
    [InlineData("bat")]
    [InlineData("Emma's")]
    [InlineData("ice-cream")]
    [InlineData("ice cream")]
    [InlineData("teachers'")]
    public void NonTemplatesAreNotIdentifiedAsTemplates(string wordValue)
    {
        var w = WordText.Parse(wordValue, CultureInfo.InvariantCulture);
        Assert.False(w.IsTemplate);
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Language;

public sealed class SentenceMeaningIdTests
{
    // Applications store these identifiers, so the hashed bytes must not change: [definition, UTF-8].
    [Theory]
    [InlineData("The cat sat on the mat.", 461905491987ul)]
    [InlineData("To be, or not to be, that is the question.", 389213881906ul)]
    public void FromDefinition_produces_platform_pinned_id(string definition, ulong expectedId)
    {
        var actual = SentenceMeaningId.FromDefinition(definition.AsSpan());
        Assert.Equal(expectedId, actual.ToUInt64());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void FromDefinition_refuses_a_blank_definition(string definition)
    {
        Assert.Equal("definition", Assert.Throws<ArgumentOutOfRangeException>(
            () => SentenceMeaningId.FromDefinition(definition)).ParamName);
    }
}

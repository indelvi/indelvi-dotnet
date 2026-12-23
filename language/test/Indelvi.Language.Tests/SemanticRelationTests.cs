// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Language;

public class SemanticRelationTests
{
    [Theory]
    [MemberData(nameof(Tags))]
    public void Parse_valid_tags(string tagStr)
    {
        var tag = SemanticRelation.ParseInvariant(tagStr);
        Assert.NotEqual(default, tag);
    }

    [Theory]
    [MemberData(nameof(Tags))]
    public void Serialize_deserialize(string tagStr)
    {
        var tag = SemanticRelation.ParseInvariant(tagStr);
        AssertJson.Roundtrip(tag);
    }

    [Fact]
    public void All_HasEveryLabelInOrder()
    {
        Assert.Equal(Tags.Select(row => row.Data), SemanticRelation.All.Select(tag => tag.ToString()));
    }

    // Applications store these labels, so none may change.
    public static readonly TheoryData<string> Tags =
    [
        "agent-action",
        "action-object",
        "agent-object",
        "possessor-possession",
        "attribute-entity",
        "action-location",
        "entity-location",
        "temporal",
        "quantitative",
        "conjunctive",
        "demonstrative-entity",
        "recurrence",
        "non-existence",
        "agent-action-object",
        "agent-action-location",
        "action-object-location",
    ];
}

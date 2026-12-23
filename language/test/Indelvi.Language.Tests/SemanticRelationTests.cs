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
    public void All_HasEveryLabel()
    {
        Assert.Equal(Tags.Select(row => row.Data).Order(), SemanticRelation.All.Select(tag => tag.ToString()).Order());
    }

    // Applications store these labels, so none may change.
    public static readonly TheoryData<string> Tags =
    [
        "action-location",
        "action-object",
        "action-object-location",
        "agent-action",
        "agent-action-location",
        "agent-action-object",
        "agent-object",
        "attribute-entity",
        "conjunctive",
        "demonstrative-entity",
        "entity-location",
        "non-existence",
        "possessor-possession",
        "quantitative",
        "recurrence",
        "temporal",
    ];
}

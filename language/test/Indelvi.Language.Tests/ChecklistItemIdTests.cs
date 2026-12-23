// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using Axiotypic.Values;

namespace Indelvi.Language;

public sealed class ChecklistItemIdTests
{
    private const string Reference = "example_item_9GSf2sLTgvBFbCYHm5Rq";

    // Observations store these identifiers, so the derivation must not change.
    [Theory]
    [InlineData("example_item_9GSf2sLTgvBFbCYHm5Rq", 965675051366ul)]
    [InlineData("example_item_kQ4vT1nZpXwR8dLmJ6Ha", 136418130371ul)]
    [InlineData("example_item_abc", 487033594569ul)]
    public void FromReference_produces_pinned_id(string reference, ulong expectedId)
    {
        var actual = ChecklistItemId.FromReference(reference.AsSpan());

        Assert.Equal(expectedId, actual.ToUInt64());
    }

    [Fact]
    public void FromReference_overloads_agree()
    {
        var identifier = Identifier.Parse(Reference, null);

        var fromIdentifier = ChecklistItemId.FromReference(identifier);
        var fromChars = ChecklistItemId.FromReference(Reference.AsSpan());
        var fromUtf8 = ChecklistItemId.FromReferenceUtf8(Encoding.UTF8.GetBytes(Reference));

        Assert.Equal(fromChars, fromIdentifier);
        Assert.Equal(fromChars, fromUtf8);
    }

    [Fact]
    public void FromReference_distinguishes_references()
    {
        var first = ChecklistItemId.FromReference("example_item_9GSf2sLTgvBFbCYHm5Rq".AsSpan());
        var second = ChecklistItemId.FromReference("example_item_9GSf2sLTgvBFbCYHm5Rr".AsSpan());

        Assert.NotEqual(first, second);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void FromReference_refuses_a_blank_reference(string reference)
    {
        Assert.Equal("reference", Assert.Throws<ArgumentOutOfRangeException>(
            () => ChecklistItemId.FromReference(reference)).ParamName);
        Assert.Equal("referenceUtf8", Assert.Throws<ArgumentOutOfRangeException>(
            () => ChecklistItemId.FromReferenceUtf8(Encoding.UTF8.GetBytes(reference))).ParamName);
    }

    [Fact]
    public void FromReference_refuses_an_uninitialized_reference()
    {
        Assert.Equal("reference", Assert.Throws<ArgumentOutOfRangeException>(
            () => ChecklistItemId.FromReference(default(Identifier))).ParamName);
    }
}

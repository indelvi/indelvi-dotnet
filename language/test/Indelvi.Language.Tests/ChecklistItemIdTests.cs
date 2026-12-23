// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using System.Text.Json;
using Axiotypic.Values;

namespace Indelvi.Language;

public sealed class ChecklistItemIdTests
{
    private const string Reference = "example_item_9GSf2sLTgvBFbCYHm5Rq";

    [Fact]
    public void SerializesToNumber()
    {
        var value = (ChecklistItemId)965675051366;
        var json = JsonSerializer.Serialize(value);
        Assert.Equal(value.ToStringInvariant(), json);
    }

    [Fact]
    public void DeserializesFromNumber()
    {
        var value = (ChecklistItemId)965675051366;
        var json = JsonSerializer.Serialize(value);
        Assert.Equal(value, JsonSerializer.Deserialize<ChecklistItemId>(json));
    }

    [Fact]
    public void GetRandomId_ReturnsValidValue()
    {
        for (var i = 0; i < 1000; i++)
        {
            var id = ChecklistItemId.GetRandomId();
            Assert.True(ChecklistItemId.IsValidValue((long)id));
        }
    }

    [Fact]
    public void ToInt64_round_trips_via_FromInt64()
    {
        var id = ChecklistItemId.FromUInt64(965675051366ul);
        var i = id.ToInt64();
        Assert.Equal(id, ChecklistItemId.FromInt64(i));
    }

    [Fact]
    public void ToUInt64_round_trips_via_FromUInt64()
    {
        var id = ChecklistItemId.FromUInt64(965675051366ul);
        var u = id.ToUInt64();
        Assert.Equal(id, ChecklistItemId.FromUInt64(u));
    }

    [Fact]
    public void FromUInt64_throws_for_out_of_range_value()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => ChecklistItemId.FromUInt64(1ul));
    }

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
    public void FromReference_is_repeatable()
    {
        Assert.Equal(
            ChecklistItemId.FromReference(Reference.AsSpan()),
            ChecklistItemId.FromReference(Reference.AsSpan()));
    }

    [Fact]
    public void FromReference_returns_id_in_valid_range()
    {
        for (var i = 0; i < 1000; i++)
        {
            var reference = Identifier.New(20, "example_item");
            var id = ChecklistItemId.FromReference(reference);
            Assert.True(ChecklistItemId.IsValidValue((long)id));
        }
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

    [Fact]
    public void GetRepeatableHashCode_is_equal_for_equal_values()
    {
        var first = ChecklistItemId.FromReference(Reference.AsSpan());
        var second = ChecklistItemId.FromReference(Reference.AsSpan());

        Assert.Equal(first.GetRepeatableHashCode(), second.GetRepeatableHashCode());
    }

    // Applications store values computed from this hash, so it must not change.
    [Theory]
    [InlineData(965675051366ul, 17275054204474977410ul)]
    [InlineData(136418130371ul, 7055133559288614479ul)]
    public void GetRepeatableHashCode_is_pinned(ulong value, ulong expected)
    {
        Assert.Equal(expected, ((ChecklistItemId)(long)value).GetRepeatableHashCode());
    }

    // The bytes of a long reference must not go on the stack.
    [Fact]
    public void FromReference_with_long_char_span_does_not_stack_overflow()
    {
        var reference = new string('a', 64 * 1024);

        var id = ChecklistItemId.FromReference(reference.AsSpan());

        Assert.True(ChecklistItemId.IsValidValue((long)id));
    }
}

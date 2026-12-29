// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic;
using Axiotypic.Values;

namespace Indelvi.Elements;

/// <summary>
/// The labels of each label type. Applications store them, so none may change.
/// </summary>
public sealed class LabelTests
{
    [Fact]
    public void SemanticRelation_HasItsStoredLabels()
    {
        AssertLabels(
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
            ],
            static label => new SemanticRelation(label),
            static label => (SemanticRelation)label);
    }

    [Fact]
    public void SentenceFunction_HasItsStoredLabels()
    {
        AssertLabels(
            ["declarative", "interrogative", "imperative", "exclamatory"],
            static label => new SentenceFunction(label),
            static label => (SentenceFunction)label);
    }

    [Fact]
    public void SentenceStructure_HasItsStoredLabels()
    {
        AssertLabels(
            ["simple", "compound", "complex", "compound-complex"],
            static label => new SentenceStructure(label),
            static label => (SentenceStructure)label);
    }

    [Fact]
    public void SignModality_HasItsStoredLabels()
    {
        AssertLabels(
            ["pictured", "spoken", "gestured", "written"],
            static label => new SignModality(label),
            static label => (SignModality)label);
    }

    // Applications store values computed from this hash, so it must not change.
    [Theory]
    [InlineData("pictured", 1403569842868618489ul)]
    [InlineData("spoken", 16641961255574744191ul)]
    [InlineData("gestured", 7028198353182132763ul)]
    [InlineData("written", 16297833141871659382ul)]
    public void SignModality_HasAPinnedRepeatableHash(string label, ulong expected)
    {
        Assert.Equal(expected, new SignModality(label).GetRepeatableHashCode());
    }

    private static void AssertLabels<T>(string[] labels, Func<string, T> create, Func<string, T> cast)
        where T : struct, IEnumeratedValue<T>, IEquatableValue<T, AsciiString>, IUtf8SpanSerializable<T>
    {
        Assert.Equal(labels, T.All.Select(static value => value.ToString()));
        Assert.DoesNotContain(typeof(T).GetMethods(), static method => method.Name == "op_Implicit");
        _ = Assert.Throws<InvalidOperationException>(static () => (AsciiString)default(T));

        Span<char> buffer = stackalloc char[64];

        foreach (var (label, value) in labels.Zip(T.All))
        {
            Assert.True(T.IsValidValue((AsciiString)label));
            Assert.InRange(label.Length, 1, T.MaxSerializedByteLength);

            Assert.Equal(value, create(label));
            Assert.Equal(value, cast(label));
            Assert.Equal(value, T.Parse(label, null));
            Assert.Equal(value, T.Parse(label.AsSpan(), null));
            Assert.True(T.TryParse(label, null, out var parsed));
            Assert.Equal(value, parsed);

            var text = (AsciiString)value;
            Assert.Equal(label, text.ToString());
            Assert.Equal(value, (T)text);
            Assert.True(value.TryFormat(buffer, out var written, default, null));
            Assert.Equal(label, buffer[..written]);

            // Exactly one of the values equals this one.
            _ = Assert.Single(T.All, other => other == value);
            Assert.Equal(labels.Length - 1, T.All.Count(other => other != value));

            Assert.Equal($"\"{label}\"", JsonSerializer.Serialize(value));
            Assert.Equal(value, JsonSerializer.Deserialize<T>($"\"{label}\""));
            AssertJson.IsKey(value, label);
        }

        foreach (var text in new[] { "", "unknown", labels[0].ToUpperInvariant(), labels[0] + " " })
        {
            Assert.False(T.IsValidValue((AsciiString)text));

            _ = Assert.Throws<ArgumentOutOfRangeException>(() => create(text));
            _ = Assert.Throws<ArgumentOutOfRangeException>(() => cast(text));
            _ = Assert.Throws<FormatException>(() => T.Parse(text, null));
            Assert.False(T.TryParse(text, null, out _));
            _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<T>($"\"{text}\""));
        }

        // The text becomes ASCII before the check of the label.
        _ = Assert.Throws<FormatException>(() => create("é"));
        _ = Assert.Throws<FormatException>(() => cast("é"));
    }
}

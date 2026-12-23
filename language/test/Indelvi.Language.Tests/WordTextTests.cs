// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Axiotypic.Language.Annotations;

namespace Indelvi.Language;

public class WordTextTests
{
    /// <summary>
    /// Checks round trips for words whose escaped UTF-8 length exceeds their character count.
    /// The reader must apply <see cref="WordText.MaxSerializedCharLength"/> to the decoded value.
    /// </summary>
    [Theory]
    [MemberData(nameof(WordsAndEncoders))]
    public void Serialize_deserialize_with_encoder(string value, JsonSerializerOptions options)
    {
        var word = WordText.Parse(value, CultureInfo.InvariantCulture);
        AssertJson.Roundtrip(word, options);
    }

    [Theory]
    [MemberData(nameof(Words))]
    public void Serialize_deserialize(string value)
    {
        var word = WordText.Parse(value, CultureInfo.InvariantCulture);
        AssertJson.Roundtrip(word);
    }

    /// <summary>
    /// Checks that a decoded word exceeding the character limit is rejected with each encoder.
    /// </summary>
    [Theory]
    [MemberData(nameof(Encoders))]
    public void Deserialize_rejects_a_word_over_the_limit(JsonSerializerOptions options)
    {
        var tooLong = new string('a', WordText.MaxSerializedCharLength + 1);
        var json = JsonSerializer.Serialize(tooLong, options);

        var exception = Assert.Throws<JsonException>(
            () => JsonSerializer.Deserialize<WordText>(json, options));

        Assert.Contains("too long", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Checks rejection of input beyond the six-to-one escaped-length bound. The test observes
    /// rejection, not whether it happened before or after decoding.
    /// </summary>
    [Fact]
    public void Deserialize_rejects_an_escaped_value_on_its_wire_length()
    {
        var json = EscapedJson(WordText.MaxSerializedCharLength + 1);

        Assert.True(WireLength(json) > WordText.MaxSerializedCharLength * 6);

        var exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<WordText>(json));

        Assert.Contains("too long", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Checks rejection of a decoded word that exceeds the limit while its escaped length stays
    /// within the preliminary six-to-one bound.
    /// </summary>
    [Fact]
    public void Deserialize_rejects_an_escaped_value_once_decoded()
    {
        const int escapes = 2;
        var json = EscapedJson(escapes, plain: WordText.MaxSerializedCharLength + 1 - escapes);

        Assert.True(WireLength(json) <= WordText.MaxSerializedCharLength * 6);

        var exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<WordText>(json));

        Assert.Contains("too long", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A JSON string of <paramref name="escapes"/> escaped letters, each six bytes, and then
    /// <paramref name="plain"/> letters that are not escaped. The raw string literal keeps the backslash.
    /// </summary>
    private static string EscapedJson(int escapes, int plain = 0)
    {
        return "\""
            + string.Concat(Enumerable.Repeat("""\u0061""", escapes))
            + new string('a', plain)
            + "\"";
    }

    /// <summary>
    /// The bytes that the reader measures: the JSON string without its quotes, all ASCII.
    /// </summary>
    private static int WireLength(string json)
    {
        return json.Length - 2;
    }

    /// <summary>
    /// Words chosen for how they measure rather than for what they mean: each sits close to
    /// <see cref="WordText.MaxSerializedCharLength"/> and differs from its own byte length under at
    /// least one of the encoders in use.
    /// </summary>
    private static readonly string[] s_words =
    [
        // At the limit and plain ASCII: as many bytes as characters under any encoder.
        "Llanfairpwllgwyngyllgogerychwyrn",
        // 31 characters, but 41 bytes under an encoder that escapes the apostrophe.
        "sister-in-law's-godmother's-cat",
        // 30 characters and 31 UTF-8 bytes, 35 once the framework default escapes the umlaut.
        "Geschwindigkeitsüberschreitung",
        // Two bytes per letter: 23 and 22 characters, 46 and 44 bytes.
        "переосвидетельствование",
        "ηλεκτροεγκεφαλογράφημα",
        // The two apostrophes a word may carry, one of which is itself three UTF-8 bytes.
        "aujourd'hui",
        "aujourd’hui",
        "cat",
        "{{ child_given_name }}",
    ];

    private static readonly JsonSerializerOptions[] s_encoders =
    [
        new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) },
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping },
    ];

    public static TheoryData<string> Words => [.. s_words];

    public static TheoryData<JsonSerializerOptions> Encoders => [.. s_encoders];

    public static TheoryData<string, JsonSerializerOptions> WordsAndEncoders()
    {
        var data = new TheoryData<string, JsonSerializerOptions>();

        foreach (var word in s_words)
        {
            foreach (var encoder in s_encoders)
            {
                data.Add(word, encoder);
            }
        }

        return data;
    }

    [Fact]
    public void Equals_WordText_ComparesUnderlyingValue()
    {
        var token = (TokenText)"cat";
        var word = (WordText)"cat";

        Assert.True(token.Equals(word, StringComparison.Ordinal));
    }

    [Fact]
    public void ImplicitConversion_FromWordText_PreservesValue()
    {
        var word = (WordText)"hello";
        TokenText token = word;

        Assert.True(token.Equals("hello", StringComparison.Ordinal));
    }

    [Fact]
    public void ExplicitConversion_ToWordText_PreservesValue()
    {
        var token = (TokenText)"hello";
        var word = (WordText)token;

        Assert.True(word.Equals("hello", StringComparison.Ordinal));
    }

    [Fact]
    public void WordTextEquality_WithTokenText_ComparesOrdinally()
    {
        var word = (WordText)"cat";

        Assert.True(word == (TokenText)"cat");
        Assert.False(word != (TokenText)"cat");
        Assert.False(word == (TokenText)"Cat");
        Assert.True(word != (TokenText)"Cat");
    }

    // TokenText converts to CharSequence. Binding to Equals(object) would lose value equality.
    [Fact]
    public void WordTextEquals_WithTokenText_ComparesUnderlyingValue()
    {
        var word = (WordText)"cat";
        var token = (TokenText)"cat";

#pragma warning disable CA1307 // The overload without a StringComparison is what this test binds
        Assert.True(word.Equals(token));
        Assert.False(word.Equals((TokenText)"CAT"));
#pragma warning restore CA1307
        Assert.True(word.Equals((TokenText)"CAT", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void WordTextEquality_WithString_ComparesOrdinally()
    {
        var word = (WordText)"cat";

        Assert.True(word == "cat");
        Assert.False(word != "cat");
        Assert.False(word == "Cat");
        Assert.True(word != "Cat");
        Assert.False(word == null!);
        Assert.True(word != null!);
        Assert.False(default(WordText) == null!);
    }
}

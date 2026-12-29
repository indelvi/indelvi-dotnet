// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Axiotypic.Language.Annotations;

namespace Indelvi.Elements;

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

        Assert.Contains(nameof(WordText), exception.Message, StringComparison.Ordinal);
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

        Assert.Contains(nameof(WordText), exception.Message, StringComparison.Ordinal);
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

        Assert.Contains(nameof(WordText), exception.Message, StringComparison.Ordinal);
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
        "a",
        "cat",
        "ice cream",
        "teachers'",
        "{{ child_given_name }}",
        // Each letter is two characters and four UTF-8 bytes. 16 of them reach the limit, and an encoder that escapes
        // them writes the most bytes that a word can have.
        string.Concat(Enumerable.Repeat("\U00020BB7", WordText.MaxSerializedCharLength / 2)),
        // Hindi for "Hindi", with three vowel signs or marks.
        "\u0939\u093F\u0928\u094D\u0926\u0940",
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

    // Applications store words, so a word that is valid now must stay valid.
    [Theory]
    [InlineData("television")]
    [InlineData("a")]
    [InlineData("Emma's")]
    [InlineData("teachers'")]
    [InlineData("ice-cream")]
    [InlineData("ice cream")]
    // An abbreviation keeps the period that closes it.
    [InlineData("Mr.")]
    [InlineData("字")]
    // Any white space and any number of inner marks are valid.
    [InlineData("ice\ncream")]
    [InlineData("ice  cream")]
    [InlineData("a--b")]
    // Combining marks: one accent, two on the same letter, and one before an apostrophe.
    [InlineData("cafe\u0301")]
    [InlineData("vie\u0323\u0302t")]
    [InlineData("cafe\u0301's")]
    // Hindi, Thai and Arabic, with vowel signs and other marks.
    [InlineData("\u0939\u093F\u0928\u094D\u0926\u0940")]
    [InlineData("\u0E17\u0E35\u0E48")]
    [InlineData("\u0643\u064F\u062A\u064F\u0628")]
    // Letters beyond U+FFFF: alone, first, last, and with a mark that is also beyond U+FFFF.
    [InlineData("\U00020BB7")]
    [InlineData("\U00020BB7\u7530")]
    [InlineData("\u7530\U00020BB7")]
    [InlineData("\U00020BB7\U000E0100")]
    public void Parse_AcceptsAWord(string value)
    {
        var word = WordText.Parse(value, CultureInfo.InvariantCulture);

        Assert.False(word.IsTemplate);
        Assert.Equal(value, word.ToString());
        Assert.Equal(value, word.Span);
    }

    [Theory]
    [InlineData("{{ child_name }}")]
    [InlineData("{{child_name}}")]
    [InlineData("{{abcd}}")]
    [InlineData("{{ abcdefghijklmnopqrstuvwxyz }}")]
    [InlineData("{{\tchild_name\n}}")]
    public void Parse_AcceptsATemplate(string value)
    {
        var word = WordText.Parse(value, CultureInfo.InvariantCulture);

        Assert.True(word.IsTemplate);
        Assert.Equal(value, word.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("-television")]
    [InlineData("television-")]
    [InlineData("television ")]
    [InlineData(" television")]
    [InlineData("'ball")]
    [InlineData("b:at")]
    [InlineData("7up")]
    // A period is valid only at the end.
    [InlineData(".")]
    [InlineData(".Mr")]
    [InlineData("M.r")]
    [InlineData("e.g.")]
    [InlineData("{")]
    [InlineData("{child_name}")]
    [InlineData("{{child_name}")]
    [InlineData("{{  child_name  }}")]
    [InlineData("{{CHILD_NAME}}")]
    [InlineData("{{child_name1}}")]
    [InlineData("{{ child_name}}")]
    [InlineData("{{child_name }}")]
    [InlineData("{{ ab }}")]
    [InlineData("{{abc}}")]
    [InlineData("{{child_subject_given_name_id}}")]
    // A combining mark needs a letter before it.
    [InlineData("\u0301")]
    [InlineData("\u0301a")]
    [InlineData("a'\u0301")]
    [InlineData("a \u0301b")]
    [InlineData("a-\u0301b")]
    [InlineData("a.\u0301")]
    // A mark that encloses a letter, the two invisible joiners, and an emoji.
    [InlineData("a\u20DD")]
    [InlineData("a\u200Cb")]
    [InlineData("a\u200Db")]
    [InlineData("a\U0001F600")]
    public void Parse_RefusesOtherText(string value)
    {
        AssertRefused(value);
    }

    // An attribute cannot hold half of a surrogate pair, so these are not in the theory above.
    [Fact]
    public void Parse_RefusesHalfOfASurrogatePair()
    {
        AssertRefused("a\uD842");
        AssertRefused("\uDFB7a");
        AssertRefused("a\uD842b");
        AssertRefused("\uDFB7\uD842");
    }

    [Fact]
    public void Parse_CountsASurrogatePairAsTwoCharacters()
    {
        const string letter = "\U00020BB7";

        Assert.Equal(32, WordText.Parse(new string('a', 30) + letter, CultureInfo.InvariantCulture).Length);
        AssertRefused(new string('a', 31) + letter);
    }

    private static void AssertRefused(string value)
    {
        Assert.False(WordText.TryParse(value, CultureInfo.InvariantCulture, out _));
        _ = Assert.Throws<FormatException>(() => WordText.Parse(value, CultureInfo.InvariantCulture));
        _ = Assert.Throws<ArgumentOutOfRangeException>("word", () => new WordText(value));
        _ = Assert.Throws<ArgumentOutOfRangeException>("word", () => new WordText(value.AsMemory()));
    }

    [Fact]
    public void Constructor_RejectsNullWord()
    {
        _ = Assert.Throws<ArgumentNullException>("word", () => new WordText((string)null!));
    }

    [Fact]
    public void CreateNew_NormalizesInputAndParsePreservesStoredText()
    {
        const string text = "cafe\u0301";

        Assert.True(WordText.TryCreateNew(text, out var word));
        Assert.Equal("café", word.ToString());
        Assert.Equal(word, WordText.CreateNew(text));
        Assert.Equal(text, WordText.Parse(text, CultureInfo.InvariantCulture).ToString());
        AssertJson.Roundtrip(new WordText(text));
    }

    [Fact]
    public void CreateNew_AppliesTheLengthLimitAfterNormalization()
    {
        var text = new string('a', WordText.MaxSerializedCharLength - 1) + "e\u0301";

        Assert.True(WordText.TryCreateNew(text, out var word));
        Assert.Equal(WordText.MaxSerializedCharLength, word.Length);
        Assert.Equal(word, WordText.CreateNew(text));
        Assert.False(WordText.TryParse(text, CultureInfo.InvariantCulture, out _));
    }

    [Fact]
    public void CreateNew_RejectsNull()
    {
        Assert.False(WordText.TryCreateNew(null, out var word));
        Assert.Equal(default, word);
        _ = Assert.Throws<ArgumentNullException>("word", () => WordText.CreateNew(null!));
    }

    [Fact]
    public void CreateNew_RejectsMalformedUtf16()
    {
        AssertNewWordRefused("a\uD842");
        AssertNewWordRefused("\uDFB7a");
    }

    private static void AssertNewWordRefused(string value)
    {
        Assert.False(WordText.TryCreateNew(value, out var word));
        Assert.Equal(default, word);
        _ = Assert.Throws<ArgumentOutOfRangeException>("word", () => WordText.CreateNew(value));
    }

    [Theory]
    [MemberData(nameof(Words))]
    public void IsValidNewValue_AcceptsAWordOnOneLine(string value)
    {
        Assert.True(WordText.IsValidNewValue(value));
        Assert.True(WordText.TryCreateNew(value, out var word));
        Assert.Equal(value, word.ToString());
        Assert.Equal(word, WordText.CreateNew(value));
    }

    // A stored word can contain a line break, so only the checks for new words refuse one.
    [Theory]
    [InlineData('\n')]
    [InlineData('\v')]
    [InlineData('\f')]
    [InlineData('\r')]
    [InlineData('\u0085')]
    [InlineData('\u2028')]
    [InlineData('\u2029')]
    public void IsValidNewValue_RefusesALineBreak(char lineBreak)
    {
        string[] stored = [$"ice{lineBreak}cream", $"{{{{{lineBreak}child_name{lineBreak}}}}}"];

        foreach (var value in stored)
        {
            Assert.False(WordText.IsValidNewValue(value));
            AssertNewWordRefused(value);
            Assert.Equal(value, new WordText(value).ToString());
            AssertJson.Roundtrip(WordText.Parse(value, CultureInfo.InvariantCulture));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("7up")]
    [InlineData("television ")]
    public void IsValidNewValue_RefusesTextThatIsNotAWord(string value)
    {
        Assert.False(WordText.IsValidNewValue(value));
        AssertNewWordRefused(value);
    }

    // Applications store values computed from this hash, so it must not change.
    [Theory]
    [InlineData("run", 8906412086750265293ul)]
    [InlineData("été", 13409084145269118960ul)]
    public void GetRepeatableHashCode_IsPinned(string value, ulong expected)
    {
        Assert.Equal(expected, new WordText(value).GetRepeatableHashCode());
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
        Assert.False(word == null);
        Assert.True(word != null);
        Assert.False(default(WordText) == null);
        Assert.False(word.Equals(null, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Equals_WithAComparison_FollowsIt()
    {
        var word = (WordText)"cat";

        Assert.True(word.Equals("CAT", StringComparison.OrdinalIgnoreCase));
        Assert.False(word.Equals("CAT", StringComparison.Ordinal));
    }

    [Fact]
    public void Words_SortByTheirCharacters()
    {
        WordText[] words = [(WordText)"cat", (WordText)"b", (WordText)"Cat", (WordText)"ca"];

        Array.Sort(words);

        Assert.Equal(["Cat", "b", "ca", "cat"], words.Select(static word => word.ToString()));
        Assert.True((WordText)"b" < (WordText)"cat");
    }

    [Fact]
    public void Constructor_CopiesTheMemory()
    {
        var characters = "cat".ToCharArray();
        var word = new WordText(characters.AsMemory());

        characters[0] = 'b';

        Assert.Equal("cat", word.ToString());
    }

    [Fact]
    public void IsValidNewValue_RefusesTextThatNormalizingMakesTooLong()
    {
        var text = new string('\u0958', 17);

        Assert.True(WordText.IsValidNewValue(text));
        Assert.Equal(34, text.Normalize().Length);
        Assert.False(WordText.IsValidNewValue(text.Normalize()));
        AssertNewWordRefused(text);
    }
}

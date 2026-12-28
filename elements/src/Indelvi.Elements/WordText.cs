// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Globalization;
using Axiotypic.Hashing;
using Axiotypic.Language.Annotations;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Elements;

/// <summary>
/// The characters of a word, or of a template that stands for a word.
/// </summary>
/// <remarks>
/// <para>
/// A word has from 1 to 32 characters and starts with a letter. Letters and apostrophes (' or ’) can follow. A
/// combining mark, such as a separate accent or a vowel sign, can follow a letter or another mark. A compound word
/// can also have hyphens and white space, but not at the end. An abbreviation such as "Mr." can end with a period.
/// White space includes a line break, but <see cref="IsValidNewValue"/> refuses one.
/// </para>
/// <para>
/// The limit counts <see cref="char"/> values. A letter or combining mark is one, or two if it is beyond U+FFFF, as in
/// some Chinese and Japanese names. The invisible characters that some Persian and Sinhala words need between letters,
/// U+200C and U+200D, are not valid.
/// </para>
/// <para>
/// The constructors, <c>Parse</c> and the JSON converter preserve the original characters. An accented letter can
/// be one character, or a letter and a mark. These forms give different words and different identifiers. Use
/// <see cref="CreateNew"/> or <see cref="TryCreateNew"/> to normalize new input before checking its length and
/// allowed characters. In invariant globalization mode, normalization leaves the characters unchanged.
/// </para>
/// <para>
/// A template such as <c>{{ child_name }}</c> stands for a word that is filled in later, such as a name. Between
/// the braces is an id of 4 to 26 lowercase ASCII letters and underscores, with one white-space character on both
/// sides or on neither. The forms with and without white space are different words.
/// </para>
/// </remarks>
[ComparableValue(RejectDefault = true)]
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(JsonSpanSerializableValueConverter<WordText, CharSequence>))]
public readonly partial struct WordText
    : IComparableValue<WordText, CharSequence>,
      ISpanSerializableValue<WordText, CharSequence>,
      IRepeatableHash64
{
    // Every character that Unicode treats as a line break.
    private static readonly SearchValues<char> s_lineBreaks = SearchValues.Create("\n\v\f\r\u0085\u2028\u2029");

    /// <summary>Parses a stored word without normalizing it. Use <see cref="CreateNew"/> for new input.</summary>
    public static WordText Parse(ReadOnlySpan<char> s)
    {
        return Parse(s, null);
    }

    /// <summary>
    /// The maximum number of characters used to serialize a
    /// <see cref="WordText"/> value.
    /// </summary>
    public static int MaxSerializedCharLength => 32;

    /// <summary>Gets whether this value has been initialized and can be formatted or serialized.</summary>
    public bool IsInitialized => !_value.IsEmpty;

    /// <summary>
    /// Initializes a new <see cref="WordText"/> from a <see cref="string"/>.
    /// </summary>
    /// <param name="word">The characters of the word.</param>
    /// <exception cref="ArgumentNullException"><paramref name="word"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="word"/> is not a valid word or template.</exception>
    public WordText(string word)
    {
        ArgumentNullException.ThrowIfNull(word);
        this = FromWord((CharSequence)word);
    }

    /// <summary>
    /// Initializes a new <see cref="WordText"/> from a
    /// <see cref="ReadOnlyMemory{T}"/> of <see cref="char"/>.
    /// </summary>
    /// <param name="word">The characters of the word.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="word"/> is not a valid word or template.</exception>
    public WordText(ReadOnlyMemory<char> word)
    {
        this = FromWord(new CharSequence(word));
    }

    private static WordText FromWord(CharSequence word)
    {
        return TryFromValue(word, out var result)
            ? result
            : throw new ArgumentOutOfRangeException(nameof(word), "Invalid WordText value.");
    }

    /// <summary>
    /// The number of characters in the word.
    /// </summary>
    public int Length => _value.Length;

    /// <summary>
    /// The underlying <see cref="CharSequence"/> holding the characters of the word.
    /// </summary>
    public CharSequence Value => _value;

    /// <summary>
    /// Returns <see langword="true"/> if this <see cref="WordText"/> is a
    /// template (a value enclosed in <c>{{</c> and <c>}}</c>).
    /// </summary>
    public bool IsTemplate => !_value.IsEmpty && _value[0] == '{';

    /// <summary>
    /// A <see cref="ReadOnlySpan{T}"/> over the characters of the word.
    /// </summary>
    public ReadOnlySpan<char> Span => _value.Span;

    /// <summary>
    /// Normalizes and validates a new word or template, rejecting line breaks.
    /// </summary>
    /// <param name="word">The text entered for a new word or template.</param>
    /// <returns>The word or template after <see cref="string.Normalize()"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="word"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="word"/> contains invalid Unicode or the
    /// normalized text fails <see cref="IsValidNewValue"/>.</exception>
    /// <remarks>Use <c>Parse</c> for a stored word so that its characters and identifier stay the same.</remarks>
    public static WordText CreateNew(string word)
    {
        ArgumentNullException.ThrowIfNull(word);

        return TryCreateNew(word, out var result)
            ? result
            : throw new ArgumentOutOfRangeException(nameof(word), "Expected a valid word or template on one line.");
    }

    /// <summary>
    /// Tries to normalize and validate a new word or template, rejecting line breaks.
    /// </summary>
    /// <param name="word">The text entered for a new word or template.</param>
    /// <param name="result">The normalized word or template on success, or the default value on failure.</param>
    /// <returns><see langword="true"/> if the text can be normalized and passes <see cref="IsValidNewValue"/>,
    /// otherwise <see langword="false"/>.</returns>
    public static bool TryCreateNew([NotNullWhen(true)] string? word, out WordText result)
    {
        result = default;
        if (word is null)
        {
            return false;
        }

        CharSequence normalized;
        try
        {
            normalized = word.Normalize();
        }
        catch (ArgumentException)
        {
            // Normalize rejects malformed UTF-16, such as half of a surrogate pair.
            return false;
        }

        if (!IsValidNewValue(normalized))
        {
            return false;
        }

        result = new WordText(normalized, skipValidation: true);
        return true;
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is a valid
    /// <see cref="WordText"/> value: a word or a template, as the remarks on the type describe.
    /// </summary>
    public static bool IsValidValue(CharSequence value)
    {
        // Each read of the property makes a new span, so read it once.
        var text = value.Span;

        if (text.IsEmpty || text.Length > MaxSerializedCharLength)
        {
            return false;
        }

        return text[0] == '{' ? IsValidTemplate(text) : IsValidWord(text);
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is a valid <see cref="WordText"/> value with no
    /// line break. This checks the characters as supplied. <see cref="TryCreateNew"/> normalizes them first.
    /// </summary>
    /// <remarks>
    /// The constructors, <c>Parse</c> and the JSON converter accept a line break, because they also read the words
    /// that an application stored earlier.
    /// </remarks>
    public static bool IsValidNewValue(CharSequence value)
    {
        return IsValidValue(value) && !value.Span.ContainsAny(s_lineBreaks);
    }

    private static bool IsValidTemplate(ReadOnlySpan<char> text)
    {
        // The shortest template is "{{abcd}}": two braces, an id of four characters and two braces.
        if (text.Length < 8 || !text.StartsWith("{{") || !text.EndsWith("}}"))
        {
            return false;
        }

        var id = text[2..^2];

        // The id may have a space at both edges or at neither. The loop below refuses a space at only one.
        if (char.IsWhiteSpace(id[0]) && char.IsWhiteSpace(id[^1]))
        {
            id = id[1..^1];
        }

        if (id.Length is < 4 or > 26)
        {
            return false;
        }

        foreach (var c in id)
        {
            if (!char.IsAsciiLetterLower(c) && c != '_')
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsValidWord(ReadOnlySpan<char> text)
    {
        var canTakeMark = false;
        int length;

        for (var i = 0; i < text.Length; i += length)
        {
            // Most of a word is letters of one char, so test for them before the slower decoding.
            if (char.IsLetter(text[i]))
            {
                length = 1;
                canTakeMark = true;
                continue;
            }

            // Half of a surrogate pair is read as U+FFFD, which is not a letter.
            _ = Rune.DecodeFromUtf16(text[i..], out var rune, out length);
            var isFirst = i == 0;
            var isLast = i + length == text.Length;

            // A mark belongs to the letter before it, and a letter can have several.
            canTakeMark = Rune.IsLetter(rune) || (canTakeMark && IsCombiningMark(rune));

            var isAllowed = canTakeMark
                || (Rune.IsWhiteSpace(rune) && !isFirst && !isLast)
                || (rune.Value is '\'' or '’' && !isFirst)
                || (rune.Value == '-' && !isFirst && !isLast)
                // The period that closes an abbreviation, as in "Mr.". "M.r" is not a word.
                || (rune.Value == '.' && !isFirst && isLast);

            if (!isAllowed)
            {
                return false;
            }
        }

        return true;
    }

    // The third kind of mark, which encloses a letter in a shape such as a circle, is not part of a word.
    private static bool IsCombiningMark(Rune rune)
    {
        return Rune.GetUnicodeCategory(rune)
            is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
    }

    /// <summary>
    /// Indicates whether this word equals another <see cref="WordText"/>,
    /// using the specified <see cref="StringComparison"/>.
    /// </summary>
    public bool Equals(WordText other, StringComparison stringComparison)
    {
        return Equals(other._value, stringComparison);
    }

    /// <summary>
    /// Indicates whether this word equals the specified <see cref="CharSequence"/>
    /// using ordinal comparison.
    /// </summary>
    public bool Equals(CharSequence other)
    {
        return Equals(other, StringComparison.Ordinal);
    }

    /// <summary>
    /// Indicates whether this word equals the specified <see cref="CharSequence"/>
    /// using the given <see cref="StringComparison"/>.
    /// </summary>
    public bool Equals(CharSequence other, StringComparison stringComparison)
    {
        return _value.Equals(other, stringComparison);
    }

    /// <summary>
    /// Indicates whether this word equals the specified <see cref="string"/>
    /// using ordinal comparison.
    /// </summary>
    public bool Equals([NotNullWhen(true)] string? other)
    {
        return Equals(other, StringComparison.Ordinal);
    }

    /// <summary>
    /// Indicates whether this word equals the specified <see cref="string"/>
    /// using the given <see cref="StringComparison"/>.
    /// </summary>
    public bool Equals([NotNullWhen(true)] string? other, StringComparison stringComparison)
    {
        return other is not null && _value.Equals(other, stringComparison);
    }

#pragma warning disable CA2225 // Operator overloads have named alternates

    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="WordText"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="word"/> is not a valid word or template.</exception>
    public static explicit operator WordText(string word)
    {
        return new(word);
    }

    /// <summary>
    /// Returns <see langword="true"/> if the <see cref="WordText"/> is equal
    /// to the specified <see cref="CharSequence"/> using ordinal comparison.
    /// </summary>
    public static bool operator ==(WordText left, CharSequence right)
    {
        return left.Equals(right, StringComparison.Ordinal);
    }

    /// <summary>
    /// Returns <see langword="true"/> if the <see cref="WordText"/> is not
    /// equal to the specified <see cref="CharSequence"/> using ordinal comparison.
    /// </summary>
    public static bool operator !=(WordText left, CharSequence right)
    {
        return !left.Equals(right, StringComparison.Ordinal);
    }

    /// <summary>
    /// Returns <see langword="true"/> if the <see cref="WordText"/> is equal
    /// to the specified <see cref="string"/> using ordinal comparison.
    /// </summary>
    public static bool operator ==(WordText left, [NotNullWhen(true)] string? right)
    {
        return left.Equals(right, StringComparison.Ordinal);
    }

    /// <summary>
    /// Returns <see langword="true"/> if the <see cref="WordText"/> is not
    /// equal to the specified <see cref="string"/> using ordinal comparison.
    /// </summary>
    public static bool operator !=(WordText left, [NotNullWhen(false)] string? right)
    {
        return !left.Equals(right, StringComparison.Ordinal);
    }

    /// <summary>
    /// Converts a <see cref="WordText"/> to a <see cref="TokenText"/>.
    /// </summary>
    public static implicit operator TokenText(WordText word)
    {
        return TokenText.FromValue(word.Value);
    }

    /// <summary>
    /// Converts a <see cref="TokenText"/> to a <see cref="WordText"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="token"/> is not a valid word or template.</exception>
    public static explicit operator WordText(TokenText token)
    {
        return FromValue(token.Value);
    }

    /// <summary>
    /// Returns <see langword="true"/> if the <see cref="WordText"/> is equal
    /// to the specified <see cref="TokenText"/> using ordinal comparison.
    /// </summary>
    public static bool operator ==(WordText left, TokenText right)
    {
        return right.Equals(left.Value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Returns <see langword="true"/> if the <see cref="WordText"/> is not
    /// equal to the specified <see cref="TokenText"/> using ordinal comparison.
    /// </summary>
    public static bool operator !=(WordText left, TokenText right)
    {
        return !right.Equals(left.Value, StringComparison.Ordinal);
    }

#pragma warning restore CA2225 // Operator overloads have named alternates

    /// <summary>
    /// Returns a <see cref="WordId"/> derived from the specified
    /// <see cref="WordMeaningId"/>, this <see cref="WordText"/> and the
    /// specified <see cref="LanguageTag"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">This word, <paramref name="meaningId"/> or
    /// <paramref name="language"/> is uninitialized.</exception>
    public WordId GetId(WordMeaningId meaningId, LanguageTag language)
    {
        return WordId.FromWord(meaningId, this, language);
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }
}

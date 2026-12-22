// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json.Serialization;
using Axiotypic.Collections.Generic;
using Axiotypic.Globalization;
using Axiotypic.Values.Primitives.Hashing;

namespace Indelvi.Speech;

/// <summary>
/// A phoneme: a sound that tells one word from another in a language, such as the first sounds of
/// ⟨pin⟩ and ⟨bin⟩.
/// </summary>
/// <remarks>
/// A phoneme is an abstraction. Speakers may pronounce it in several ways, its <see cref="Allophones"/>,
/// and still hear the same phoneme.
/// </remarks>
public sealed class Phoneme : IEquatable<Phoneme>, IRepeatableHash64
{
    /// <summary>
    /// The language in which the phoneme occurs.
    /// </summary>
    [JsonPropertyName("language")]
    public LanguageCode2 Language { get; init; }

    /// <summary>
    /// The speech sound that identifies the (abstract) phoneme.
    /// </summary>
    [JsonPropertyName("abstraction")]
    public SpeechSound Abstraction { get; init; }

    /// <summary>
    /// Other speech sounds that pronounce the phoneme in the given <see cref="Language"/>.
    /// </summary>
    [JsonPropertyName("allophones")]
    public ReadOnlyValueSet<SpeechSound> Allophones
    {
        get;
        // JSON can set null, whatever the property's type says.
        init => field = value ?? [];
    } = [];

    /// <summary>
    /// Gets a value indicating whether the phoneme's <see cref="Abstraction"/> is
    /// classified as a consonant.
    /// </summary>
    [JsonIgnore]
    public bool IsConsonant => SpeechSound.IsConsonant(Abstraction);

    /// <summary>
    /// Gets a value indicating whether the phoneme's <see cref="Abstraction"/> is
    /// classified as a vowel.
    /// </summary>
    [JsonIgnore]
    public bool IsVowel => SpeechSound.IsVowel(Abstraction);

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return obj is Phoneme phoneme && Equals(phoneme);
    }

    /// <inheritdoc/>
    public bool Equals(Phoneme? other)
    {
        return other is not null
            && Language == other.Language
            && Abstraction == other.Abstraction
            && Allophones.SetEquals(other.Allophones);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        // Set equality ignores order, so XOR the distinct elements' hashes and include the count
        // to reduce collisions when element hashes cancel.
        var allophonesFold = 0;

        foreach (var allophone in Allophones)
        {
            allophonesFold ^= allophone.GetHashCode();
        }

        return HashCode.Combine(Language, Abstraction, Allophones.Count, allophonesFold);
    }

    /// <summary>
    /// Determines whether a speech sound equals <see cref="Abstraction"/> or belongs to
    /// <see cref="Allophones"/>.
    /// </summary>
    public bool IsMatch(SpeechSound sound)
    {
        return Abstraction == sound || Allophones.Contains(sound);
    }

    /// <summary>
    /// Returns a string representation of the phoneme.
    /// </summary>
    public override string ToString()
    {
        return Allophones.Count == 0
            ? $"/{Abstraction}/ ({Language})"
            : $"/{Abstraction}/ ({Language}) [ {string.Join(", ", Allophones.Select(sound => $"[{sound}]"))} ]";
    }

    /// <summary>
    /// Returns a phonemic <see cref="SpeechTranscription"/> for this phoneme's
    /// <see cref="Abstraction"/>.
    /// </summary>
    public SpeechTranscription ToTranscription()
    {
        return new(Abstraction, TranscriptionNotation.Phonemic);
    }

    /// <summary>
    /// Determines whether two <see cref="Phoneme"/> instances are equal, treating
    /// <see langword="null"/> arguments as equal to each other but not to non-null values.
    /// </summary>
    public static bool Equals(Phoneme? left, Phoneme? right)
    {
        if (left is null)
        {
            return right is null;
        }

        if (right is null)
        {
            return false;
        }

        return left.Equals(right);
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        // Match the order-independent set equality, including the count when hashes cancel.
        ulong allophonesFold = 0;

        foreach (var allophone in Allophones)
        {
            allophonesFold ^= allophone.GetRepeatableHashCode();
        }

        var hash = RepeatableHash64Provider.Default.CombineHashCodes(
            Language.GetRepeatableHashCode(),
            Abstraction.GetRepeatableHashCode());
        hash = RepeatableHash64Provider.Default.CombineHashCodes(hash, (ulong)Allophones.Count);
        hash = RepeatableHash64Provider.Default.CombineHashCodes(hash, allophonesFold);
        return hash;
    }

    /// <summary>
    /// Determines whether two <see cref="Phoneme"/> instances are equal.
    /// </summary>
    public static bool operator ==(Phoneme? left, Phoneme? right)
    {
        return Equals(left, right);
    }

    /// <summary>
    /// Determines whether two <see cref="Phoneme"/> instances are not equal.
    /// </summary>
    public static bool operator !=(Phoneme? left, Phoneme? right)
    {
        return !(left == right);
    }
}

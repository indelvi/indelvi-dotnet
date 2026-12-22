// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

/// <summary>
/// Specifies how <see cref="SpeechSymbolSequence"/> values are compared.
/// </summary>
public enum SpeechSymbolSequenceComparison
{
    /// <summary>
    /// The symbols are compared by character code value.
    /// </summary>
    Exact,

    /// <summary>
    /// Only the consonant and vowel symbols are compared. Suprasegmental symbols
    /// and diacritics are ignored. In text, a character that is not an IPA symbol, such as the
    /// 'g' on a keyboard (U+0067), is not ignored and matches nothing.
    /// </summary>
    ConsonantsAndVowels
}

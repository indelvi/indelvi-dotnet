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
    /// Only the consonant and vowel symbols are compared. Every other IPA symbol is ignored, such as a stress mark, a
    /// diacritic, a tie bar, the ejective mark or a space. The 'g' on a keyboard (U+0067) is not ignored, and does
    /// not equal 'ɡ' (U+0261). In text, any other character that is not an IPA symbol is not ignored and matches
    /// nothing.
    /// </summary>
    ConsonantsAndVowels
}

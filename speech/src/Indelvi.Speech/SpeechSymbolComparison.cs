// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

/// <summary>
/// Specifies how <see cref="SpeechSymbol"/> values are compared.
/// </summary>
/// <remarks>Passing an undefined value throws <see cref="ArgumentOutOfRangeException"/>.</remarks>
public enum SpeechSymbolComparison
{
    /// <summary>
    /// The symbols are compared by character code value.
    /// </summary>
    Exact,

    /// <summary>
    /// The symbols are compared by character code value, but each of three keyboard characters equals the IPA symbol
    /// that it stands for: 'g' (U+0067) equals 'ɡ' (U+0261), the apostrophe (U+0027) equals the ejective mark
    /// 'ʼ' (U+02BC), and '!' (U+0021) equals the click 'ǃ' (U+01C3).
    /// </summary>
    Permissive
}

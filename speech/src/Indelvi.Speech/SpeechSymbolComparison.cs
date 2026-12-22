// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Speech;

/// <summary>
/// Specifies how <see cref="SpeechSymbol"/> values are compared.
/// </summary>
public enum SpeechSymbolComparison
{
    /// <summary>
    /// The symbols are compared by character code value.
    /// </summary>
    Exact,

    /// <summary>
    /// Symbols that are equivalent are considered equal. For example, the symbols
    /// 'g' (U+0067) and 'ɡ' (U+0261) are considered equal.
    /// </summary>
    Permissive
}

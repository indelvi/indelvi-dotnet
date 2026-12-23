// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace Indelvi.Speech;

internal static class SpeechValuesMarshal
{
    public static ReadOnlySpan<char> AsChars(ReadOnlySpan<SpeechSymbol> valueSpan)
    {
        // SAFETY: SpeechSymbol is a sequential struct whose one field is a char, so the two have the
        // same size and alignment and no padding. The view is read-only, so it cannot make a symbol
        // from an unchecked char, and it keeps the span's bounds and lifetime.
        unsafe
        {
            return MemoryMarshal.Cast<SpeechSymbol, char>(valueSpan);
        }
    }

    /// <summary>
    /// Returns a view of characters as symbols. The caller must have checked that each one is a strict-IPA character.
    /// </summary>
    public static ReadOnlySpan<SpeechSymbol> AsSymbols(ReadOnlySpan<char> chars)
    {
        // SAFETY: The two types have the same layout, as above, so every char is a readable symbol. The view keeps
        // the span's bounds and lifetime. An unchecked char would make an invalid symbol but not unsafe memory.
        unsafe
        {
            return MemoryMarshal.Cast<char, SpeechSymbol>(chars);
        }
    }
}

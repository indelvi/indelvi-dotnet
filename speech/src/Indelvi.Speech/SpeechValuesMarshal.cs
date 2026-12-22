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
}

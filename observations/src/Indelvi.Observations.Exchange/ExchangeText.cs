// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers;
using System.Text;

namespace Indelvi.Observations;

internal static class ExchangeText
{
    // Record and target identifiers have at most 16 digits. TryParse alone accepts padding and trailing nulls.
    public static bool TryParseId(ReadOnlySpan<char> text, out ulong id)
    {
        id = 0;
        return text.Length is > 0 and <= 16 && text is not ['0', _, ..]
            && !text.ContainsAnyExceptInRange('0', '9')
            && ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id);
    }

    /// <summary>Refuses text that JSON cannot hold.</summary>
    /// <remarks>The JSON writer replaces an unpaired surrogate, which could make two keys equal. The dataset writer
    /// fails instead, so one row would block the whole file.</remarks>
    /// <exception cref="ArgumentException">The text contains an unpaired UTF-16 surrogate.</exception>
    public static void ThrowIfUnpairedSurrogate(ReadOnlySpan<char> text, string argument)
    {
        while (!text.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(text, out _, out var length) != OperationStatus.Done)
            {
                throw new ArgumentException("The text contains an unpaired UTF-16 surrogate.", argument);
            }

            text = text[length..];
        }
    }
}

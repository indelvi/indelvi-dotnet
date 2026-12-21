// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers;
using System.IO.Hashing;
using System.Text;
using Axiotypic.Values.Primitives.Runtime.Helpers;

namespace Indelvi.Observations;

/// <summary>
/// Maps content to a repeatable identifier within an inclusive range. Applications store these
/// identifiers, so the calculation must not change.
/// </summary>
internal static class ObservationsHashedId
{
    /// <summary>
    /// Derives an identifier from the UTF-8 encoding of <paramref name="text"/>.
    /// </summary>
    public static ulong FromText(ReadOnlySpan<char> text, ulong minimum, ulong maximum)
    {
        var count = Encoding.UTF8.GetByteCount(text);

        byte[]? rented = null;
        Span<byte> buffer = MemoryThresholds.CanStackalloc<byte>(count)
            ? stackalloc byte[count]
            : (rented = ArrayPool<byte>.Shared.Rent(count));

        try
        {
            var written = Encoding.UTF8.GetBytes(text, buffer);
            return FromBytes(buffer[..written], minimum, maximum);
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }
    }

    /// <summary>
    /// Derives an identifier from <paramref name="content"/>.
    /// </summary>
    public static ulong FromBytes(ReadOnlySpan<byte> content, ulong minimum, ulong maximum)
    {
        return minimum + (ulong)(XxHash3.HashToUInt64(content) / (decimal)ulong.MaxValue * (maximum - minimum));
    }
}

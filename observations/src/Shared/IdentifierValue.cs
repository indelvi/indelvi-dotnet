// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers;
using System.Buffers.Binary;
using System.IO.Hashing;
using System.Security.Cryptography;
using System.Text;
using Axiotypic.Values.Primitives.Runtime.Helpers;

namespace Indelvi.Observations;

/// <summary>
/// Gives the number of a derived or random identifier within an inclusive range.
/// </summary>
/// <remarks>
/// Applications store derived identifiers, and other programs repeat the calculation, so it must not change. A
/// range is much smaller than the 64-bit hash, so two inputs can give the same identifier.
/// </remarks>
internal static class IdentifierValue
{
    /// <summary>
    /// Derives a number from the parts, joined in the order of the parameters with no separators.
    /// </summary>
    /// <param name="minimum">The smallest identifier.</param>
    /// <param name="maximum">The largest identifier.</param>
    /// <param name="first">The bytes before the text.</param>
    /// <param name="text">The text, which is hashed as UTF-8.</param>
    /// <param name="second">The bytes after the text.</param>
    /// <param name="third">The bytes after <paramref name="second"/>.</param>
    public static ulong FromParts(
        ulong minimum,
        ulong maximum,
        ReadOnlySpan<byte> first,
        ReadOnlySpan<char> text,
        ReadOnlySpan<byte> second = default,
        ReadOnlySpan<byte> third = default)
    {
        var length = checked(first.Length + Encoding.UTF8.GetByteCount(text) + second.Length + third.Length);

        byte[]? rented = null;
        var buffer = MemoryThresholds.CanStackalloc<byte>(length)
            ? stackalloc byte[length]
            : (rented = ArrayPool<byte>.Shared.Rent(length));

        try
        {
            first.CopyTo(buffer);
            var written = first.Length + Encoding.UTF8.GetBytes(text, buffer[first.Length..]);

            second.CopyTo(buffer[written..]);
            written += second.Length;

            third.CopyTo(buffer[written..]);
            written += third.Length;

            return FromBytes(minimum, maximum, buffer[..written]);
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
    /// Derives a number from the bytes: hashes them and scales the 64-bit result to the range.
    /// </summary>
    public static ulong FromBytes(ulong minimum, ulong maximum, ReadOnlySpan<byte> bytes)
    {
        // The division rounds to the 28 digits of a decimal. Exact arithmetic would change some identifiers.
        return minimum + (ulong)(XxHash3.HashToUInt64(bytes) / (decimal)ulong.MaxValue * (maximum - minimum));
    }

    /// <summary>
    /// Returns a random number, with every number in the range equally likely.
    /// </summary>
    public static ulong GetRandom(ulong minimum, ulong maximum)
    {
        var count = maximum - minimum + 1;

        // Draw again from the few values above the last whole multiple of the count. They would favor low numbers.
        var limit = ulong.MaxValue - (ulong.MaxValue % count);

        Span<byte> bytes = stackalloc byte[sizeof(ulong)];
        ulong value;

        do
        {
            RandomNumberGenerator.Fill(bytes);
            value = BinaryPrimitives.ReadUInt64LittleEndian(bytes);
        }
        while (value >= limit);

        return minimum + (value % count);
    }
}

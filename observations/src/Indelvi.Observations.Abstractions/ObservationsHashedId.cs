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
    /// Derives an identifier from the text that <see cref="Uri.ToString"/> gives.
    /// </summary>
    public static ulong FromUri(Uri uri, ulong minimum, ulong maximum)
    {
        return FromText(uri.ToString(), minimum, maximum);
    }

    /// <summary>
    /// Derives the identifier of the equivalent <see cref="Uri"/> when <paramref name="text"/> is an absolute
    /// URI. Derives it from any other text as written.
    /// </summary>
    public static ulong FromUri(ReadOnlySpan<char> text, ulong minimum, ulong maximum)
    {
        // Unix parses a path with a leading slash as a URI, and Windows does not. Keep the path as written, so that
        // both give the same identifier. White space before the slash still gives different ones, and applications
        // store the results, so this rule must stay as it is.
        return text is not ['/', ..] && Uri.TryCreate(text.ToString(), UriKind.Absolute, out var uri)
            ? FromUri(uri, minimum, maximum)
            : FromText(text, minimum, maximum);
    }

    /// <summary>
    /// Derives an identifier from the UTF-8 encoding of <paramref name="text"/>.
    /// </summary>
    public static ulong FromText(ReadOnlySpan<char> text, ulong minimum, ulong maximum)
    {
        var count = Encoding.UTF8.GetByteCount(text);

        byte[]? rented = null;
        var buffer = MemoryThresholds.CanStackalloc<byte>(count)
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

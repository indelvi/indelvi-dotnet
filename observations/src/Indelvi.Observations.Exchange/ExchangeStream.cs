// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>Moves whole documents between a caller's stream and memory, because the JSON readers and
/// writers for them are synchronous.</summary>
internal static class ExchangeStream
{
    /// <summary>Reads at most one byte beyond <paramref name="maxBytes"/>, so that a reader with that limit
    /// still rejects a longer document.</summary>
    internal static async Task<MemoryStream> ReadAsync(Stream source, int maxBytes, CancellationToken cancellationToken)
    {
        var content = new MemoryStream();
        var block = new byte[4096];
        var remaining = maxBytes + 1L;
        while (remaining > 0)
        {
            var next = block.AsMemory(0, (int)Math.Min(block.Length, remaining));
            var count = await source.ReadAsync(next, cancellationToken).ConfigureAwait(false);
            if (count == 0)
            {
                break;
            }

            await content.WriteAsync(next[..count], cancellationToken).ConfigureAwait(false);
            remaining -= count;
        }

        content.Position = 0;
        return content;
    }

    /// <summary>Writes a complete document and flushes the destination, leaving it open.</summary>
    internal static async Task WriteAsync(Stream destination, MemoryStream content, CancellationToken cancellationToken)
    {
        content.Position = 0;
        await content.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);
        await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
    }
}

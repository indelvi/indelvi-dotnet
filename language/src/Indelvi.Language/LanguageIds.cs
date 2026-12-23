// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers.Binary;
using System.IO.Hashing;
using System.Security.Cryptography;
using Indelvi.Observations;

namespace Indelvi.Language;

/// <summary>
/// The range that every language identifier shares: <see cref="WordId"/>, <see cref="WordMeaningId"/>,
/// <see cref="SentenceId"/>, <see cref="SentenceMeaningId"/>, <see cref="ChecklistItemId"/> and
/// <see cref="TranscriptionId"/>.
/// </summary>
/// <remarks>
/// Identifiers of different types can have the same number, so store the type with the number.
/// </remarks>
public static class LanguageIds
{
    /// <summary>The smallest valid identifier value.</summary>
    public const ulong MinIdValue = 100000000001;

    /// <summary>The largest valid identifier value.</summary>
    public const ulong MaxIdValue = 999999999999;

    /// <summary>The numeric span between the valid identifier bounds, equal to <see cref="MaxIdValue"/> minus <see cref="MinIdValue"/>.</summary>
    public const ulong MaxRange = MaxIdValue - MinIdValue;

    /// <summary>
    /// Hashes the bytes and scales the 64-bit result to the range of identifiers.
    /// </summary>
    /// <remarks>
    /// Applications store the identifiers derived here, and other programs repeat the calculation, so it must
    /// not change. The range is much smaller than the hash, so two inputs can give the same identifier.
    /// </remarks>
    internal static ulong GetHashedIdValue(ReadOnlySpan<byte> bytes)
    {
        return MinIdValue + (ulong)(XxHash3.HashToUInt64(bytes) / (decimal)ulong.MaxValue * MaxRange);
    }

    /// <summary>
    /// Returns the value of an identifier that an observation takes as its parameter.
    /// </summary>
    /// <exception cref="ParameterTypeMismatchException">The identifier is uninitialized.</exception>
    /// <remarks>
    /// The JSON converters write an uninitialized identifier as zero and then refuse to read it, so an observation
    /// that used one could be stored but not read back.
    /// </remarks>
    internal static ulong GetParameterId(ulong value)
    {
        return value != 0
            ? value
            : throw new ParameterTypeMismatchException("An uninitialized identifier does not identify anything.");
    }

    internal static ulong GetRandomIdValue()
    {
        const ulong range = MaxRange + 1;
        var limit = ulong.MaxValue - (ulong.MaxValue % range);

        Span<byte> bytes = stackalloc byte[sizeof(ulong)];
        ulong value;

        do
        {
            RandomNumberGenerator.Fill(bytes);
            value = BinaryPrimitives.ReadUInt64LittleEndian(bytes);
        }
        while (value >= limit);

        return MinIdValue + (value % range);
    }
}

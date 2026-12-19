// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Indelvi.Observations;

/// <summary>
/// Generates random values for observation identifiers.
/// </summary>
internal static class ObservationsRandom
{
    /// <summary>
    /// Returns a random <see cref="ulong"/> in the range <c>[<paramref name="fromInclusive"/>, <paramref name="toExclusive"/>)</c>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if <paramref name="fromInclusive"/> is not less than <paramref name="toExclusive"/>.</exception>
    public static ulong GetUInt64Value(ulong fromInclusive, ulong toExclusive)
    {
        if (fromInclusive >= toExclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(toExclusive), "Maximum must be greater than minimum.");
        }

        var range = toExclusive - fromInclusive;
        return fromInclusive + GetUInt64ValueBelow(range);
    }

    private static ulong GetUInt64ValueBelow(ulong exclusiveUpperBound)
    {
        ArgumentOutOfRangeException.ThrowIfZero(exclusiveUpperBound);

        var range = exclusiveUpperBound - 1;

        if (range == 0)
        {
            return 0;
        }

        var mask = range;
        mask |= mask >> 1;
        mask |= mask >> 2;
        mask |= mask >> 4;
        mask |= mask >> 8;
        mask |= mask >> 16;
        mask |= mask >> 32;

        Span<byte> randomBytes = stackalloc byte[sizeof(ulong)];
        ulong result;

        do
        {
            RandomNumberGenerator.Fill(randomBytes);
            result = BinaryPrimitives.ReadUInt64LittleEndian(randomBytes) & mask;
        }
        while (result > range);

        return result;
    }
}

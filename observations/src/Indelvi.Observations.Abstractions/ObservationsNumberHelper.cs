// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Numeric limits and normalisation for observation values.
/// </summary>
internal static class ObservationsNumberHelper
{
    /// <summary>
    /// The largest safe integer for IEEE 754 double precision (2^53 - 1). All integers from its
    /// negative value through its positive value have distinct, exact representations.
    /// </summary>
    // https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Global_Objects/Number/MAX_SAFE_INTEGER
    public const long MaxJsonSafeInteger = 9007199254740991;

    // The repeatable hash provider hashes the decimal bits, including scale and sign.
    // Division by one at maximum scale removes trailing zeros without rounding.
    public static decimal NormalizeForHash(decimal value)
    {
        return value == 0m ? 0m : value / 1.0000000000000000000000000000m;
    }
}

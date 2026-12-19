// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Limits for identifiers that readers can represent exactly as JSON numbers.
/// </summary>
internal static class ObservationsNumberHelper
{
    /// <summary>
    /// The largest safe integer for IEEE 754 double precision (2^53 - 1). All integers from its
    /// negative value through its positive value have distinct, exact representations.
    /// </summary>
    // https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Global_Objects/Number/MAX_SAFE_INTEGER
    public const long MaxJsonSafeInteger = 9007199254740991;
}

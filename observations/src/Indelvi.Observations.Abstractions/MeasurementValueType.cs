// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Identifies the type of underlying value provided by an observation value.
/// </summary>
/// <remarks>
/// A value type says which values can occur. What may be done with them is the job of
/// <see cref="MeasurementLevel"/>.
/// </remarks>
public enum MeasurementValueType
{
    /// <summary>
    /// A binary value.
    /// </summary>
    Binary = 0,

    /// <summary>
    /// An unsigned 8-bit integer that is the code of a category. The measurement level of the
    /// measure says whether the codes are ordered.
    /// </summary>
    Category = 1,

    /// <summary>
    /// An unsigned 64-bit integer representing a count in the inclusive range
    /// of 0 to 9007199254740991.
    /// </summary>
    Count = 2,

    /// <summary>
    /// A <see cref="Decimal"/> value representing an amount in the inclusive range
    /// of 0 to 999999999999.9999999999999999.
    /// </summary>
    Amount = 3,

    /// <summary>
    /// A <see cref="Decimal"/> value representing a signed ratio in the inclusive range
    /// of -1.000000000000000000 to 1.000000000000000000.
    /// </summary>
    SignedRatio = 4,

    /// <summary>
    /// A <see cref="Decimal"/> value representing a proportion of a whole in the inclusive range
    /// of 0 to 1.000000000000000000.
    /// </summary>
    /// <remarks>
    /// The number was that of a frequency kind, which no observation value ever carried.
    /// </remarks>
    Proportion = 5,
}

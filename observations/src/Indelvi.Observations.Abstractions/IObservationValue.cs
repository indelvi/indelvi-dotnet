// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;

namespace Indelvi.Observations;

/// <summary>
/// Provides the underlying value from an observation value.
/// </summary>
/// <remarks>
/// Implement <see cref="ValueType"/> and the getter for that type. The getters throw by default, so
/// omitting the one that is needed fails only when it is called. For recording, constrain the value to
/// <see cref="IMeasureValue"/> or, for a measure with a parameter, <see cref="IParameterizedMeasureValue"/>.
/// </remarks>
public interface IObservationValue
{
    /// <summary>
    /// Gets whether the default value of this type represents a valid value.
    /// </summary>
    /// <remarks>
    /// Override this for types that reserve the default value for an uninitialized instance.
    /// A valid default does not imply that the type supports recording. See <see cref="IMeasureValue"/>
    /// and <see cref="IParameterizedMeasureValue"/> for the supported types.
    /// </remarks>
    static virtual bool IsDefaultValid => true;

    /// <summary>
    /// The minimum value of a count.
    /// </summary>
    const ulong MinCount = 0u;

    /// <summary>
    /// The maximum value of a count.
    /// </summary>
    const ulong MaxCount = 9007199254740991u;

    /// <summary>
    /// The minimum value of an amount.
    /// </summary>
    const decimal MinAmount = 0.0000000000000000m;

    /// <summary>
    /// The maximum value of an amount.
    /// </summary>
    const decimal MaxAmount = 999999999999.9999999999999999m;

    /// <summary>
    /// The minimum value of a signed ratio.
    /// </summary>
    const decimal MinSignedRatio = -1.000000000000000000m;

    /// <summary>
    /// The maximum value of a signed ratio.
    /// </summary>
    const decimal MaxSignedRatio = 1.000000000000000000m;

    /// <summary>
    /// The minimum value of a proportion.
    /// </summary>
    const decimal MinProportion = 0.000000000000000000m;

    /// <summary>
    /// The maximum value of a proportion.
    /// </summary>
    const decimal MaxProportion = 1.000000000000000000m;

    /// <summary>
    /// Indicates the type of underlying value provided.
    /// </summary>
    MeasurementValueType ValueType { get; }

    /// <summary>
    /// Gets the strongest measurement level that values of this type support.
    /// </summary>
    /// <remarks>
    /// A measure can declare this level or a weaker one. A count supports
    /// <see cref="MeasurementLevel.Absolute"/> and can be treated as ordinal. A rating whose
    /// categories are ordered supports <see cref="MeasurementLevel.Ordinal"/> and cannot be
    /// declared interval. The level is the same for every value of the type.
    /// </remarks>
    MeasurementLevel StrongestLevel { get; }

    /// <summary>
    /// Gets a binary value.
    /// </summary>
    /// <returns>A <see cref="bool"/> value.</returns>
    /// <exception cref="ValueTypeMismatchException"><see cref="ValueType"/> is not
    /// <see cref="MeasurementValueType.Binary"/>.</exception>
    bool GetBinary()
    {
        return ThrowValueMismatchException<bool>();
    }

    /// <summary>
    /// Gets the code of a category.
    /// </summary>
    /// <returns>
    /// A <see cref="byte"/> value that is the code of a category. The measurement level of the
    /// measure says whether the codes are ordered.
    /// </returns>
    /// <exception cref="ValueTypeMismatchException"><see cref="ValueType"/> is not
    /// <see cref="MeasurementValueType.Category"/>.</exception>
    byte GetCategory()
    {
        return ThrowValueMismatchException<byte>();
    }

    /// <summary>
    /// Gets a count value.
    /// </summary>
    /// <returns>
    /// A <see cref="ulong"/> value in the inclusive range <see cref="MinCount"/> to
    /// <see cref="MaxCount"/>.
    /// </returns>
    /// <exception cref="ValueTypeMismatchException"><see cref="ValueType"/> is not
    /// <see cref="MeasurementValueType.Count"/>.</exception>
    ulong GetCount()
    {
        return ThrowValueMismatchException<ulong>();
    }

    /// <summary>
    /// Gets an amount value.
    /// </summary>
    /// <returns>
    /// A <see cref="decimal"/> value in the inclusive range <see cref="MinAmount"/> to
    /// <see cref="MaxAmount"/>.
    /// </returns>
    /// <exception cref="ValueTypeMismatchException"><see cref="ValueType"/> is not
    /// <see cref="MeasurementValueType.Amount"/>.</exception>
    decimal GetAmount()
    {
        return ThrowValueMismatchException<decimal>();
    }

    /// <summary>
    /// Gets a signed ratio value.
    /// </summary>
    /// <returns>
    /// A <see cref="decimal"/> value in the inclusive range <see cref="MinSignedRatio"/> to
    /// <see cref="MaxSignedRatio"/>.
    /// </returns>
    /// <exception cref="ValueTypeMismatchException"><see cref="ValueType"/> is not
    /// <see cref="MeasurementValueType.SignedRatio"/>.</exception>
    decimal GetSignedRatio()
    {
        return ThrowValueMismatchException<decimal>();
    }

    /// <summary>
    /// Gets a proportion value.
    /// </summary>
    /// <returns>
    /// A <see cref="decimal"/> value in the inclusive range <see cref="MinProportion"/> to
    /// <see cref="MaxProportion"/>.
    /// </returns>
    /// <exception cref="ValueTypeMismatchException"><see cref="ValueType"/> is not
    /// <see cref="MeasurementValueType.Proportion"/>.</exception>
    decimal GetProportion()
    {
        return ThrowValueMismatchException<decimal>();
    }

    /// <summary>
    /// Throws a <see cref="ValueTypeMismatchException"/> indicating that the observation
    /// value does not support the requested value type.
    /// </summary>
    /// <typeparam name="T">The return type expected by the caller (never returned).</typeparam>
    [DoesNotReturn]
    static T ThrowValueMismatchException<T>()
    {
        throw new ValueTypeMismatchException(
            "The observation value does not support the requested value type.");
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Conversion helpers that project an <see cref="IObservationValue"/> to a
/// uniform numeric representation, regardless of the underlying
/// <see cref="MeasurementValueType"/>.
/// </summary>
public static class ObservationValueExtensions
{
    /// <summary>
    /// Converts an observation value to <see cref="double"/>, dispatching on
    /// <see cref="IObservationValue.ValueType"/>.
    /// </summary>
    /// <param name="value">The observation value. Must not be null.</param>
    /// <returns>
    /// A <see cref="double"/> representation: <c>0</c> or <c>1</c> for
    /// <see cref="MeasurementValueType.Binary"/>; the underlying numeric value
    /// for category, count, amount, signed ratio and proportion types. A category gives its
    /// code, which is a number only in the sense the measure's level allows.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="value"/> reports a <see cref="MeasurementValueType"/>
    /// not handled by this method.
    /// </exception>
    public static double ConvertToDouble(this IObservationValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return ToDouble(value);
    }

    /// <summary>
    /// Converts an observation value to <see cref="decimal"/>, dispatching on
    /// <see cref="IObservationValue.ValueType"/>.
    /// </summary>
    /// <param name="value">The observation value. Must not be null.</param>
    /// <returns>
    /// A <see cref="decimal"/> representation: <c>0</c> or <c>1</c> for
    /// <see cref="MeasurementValueType.Binary"/>; the underlying value for
    /// category, count, amount, signed ratio and proportion types. A category gives its code,
    /// which is a number only in the sense the measure's level allows.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="value"/> reports a <see cref="MeasurementValueType"/>
    /// not handled by this method.
    /// </exception>
    public static decimal ConvertToDecimal(this IObservationValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return ToDecimal(value);
    }

    // Every integer value is below 2^53, so it converts exactly through decimal.
    internal static double ToDouble<TValue>(TValue value) where TValue : IObservationValue
    {
        return (double)ToDecimal(value);
    }

    // The type parameter avoids boxing a value whose type the caller knows.
    internal static decimal ToDecimal<TValue>(TValue value) where TValue : IObservationValue
    {
        return value.ValueType switch
        {
            MeasurementValueType.Binary => value.GetBinary() ? 1 : 0,
            MeasurementValueType.Category => value.GetCategory(),
            MeasurementValueType.Count => value.GetCount(),
            MeasurementValueType.Amount => value.GetAmount(),
            MeasurementValueType.SignedRatio => value.GetSignedRatio(),
            MeasurementValueType.Proportion => value.GetProportion(),
            _ => ThrowHelper.ThrowArgumentOutOfRangeException<decimal>(nameof(value)),
        };
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Projects an observation value to a number. Each package that needs this compiles its own copy, because an
/// internal member shared between separately versioned packages can break one that is already published.
/// </summary>
internal static class ObservationValueNumber
{
    // Every integer value is below 2^53, so it converts exactly through decimal.
    public static double ToDouble<TValue>(TValue value) where TValue : IObservationValue
    {
        return (double)ToDecimal(value);
    }

    // The type parameter avoids boxing a value whose type the caller knows.
    public static decimal ToDecimal<TValue>(TValue value) where TValue : IObservationValue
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

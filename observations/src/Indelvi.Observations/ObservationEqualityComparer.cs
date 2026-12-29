// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Provides <see cref="IEqualityComparer{T}"/> implementations for observation types.
/// </summary>
/// <typeparam name="T">The observation type being compared.</typeparam>
public abstract class ObservationEqualityComparer<T> : EqualityComparer<T>
    where T : IObservation
{
    /// <summary>
    /// An equality comparer that treats two observations as equal when they share the same
    /// <see cref="IObservation.MeasureId"/> and any parameter, so they describe the same measurement.
    /// </summary>
    public static IEqualityComparer<T> Measurement { get; } = new MeasurementEqualityComparer();

    private class MeasurementEqualityComparer : ObservationEqualityComparer<T>
    {
        public override bool Equals(T? x, T? y)
        {
            // IEqualityComparer<T>.Equals contract: both-null is equal; either-null
            // with the other non-null is not equal.
            if (x is null)
            {
                return y is null;
            }

            if (y is null)
            {
                return false;
            }

            return x.MeasureId == y.MeasureId
                && (x is Observation first && y is Observation second
                    ? first.HasSameParameter(second)
                    : Equals(x.Parameter, y.Parameter));
        }

        public override int GetHashCode(T obj)
        {
            ArgumentNullException.ThrowIfNull(obj);
            return obj is Observation observation
                ? observation.GetMeasurementKeyHashCode()
                : HashCode.Combine(obj.MeasureId, obj.Parameter);
        }
    }
}

/// <summary>
/// Provides non-generic access to the equality comparers exposed by <see cref="ObservationEqualityComparer{T}"/>.
/// </summary>
public static class ObservationEqualityComparer
{
    /// <summary>
    /// An equality comparer that treats two <see cref="IObservation"/> instances as equal when they
    /// describe the same measurement (same <see cref="IObservation.MeasureId"/> and parameter).
    /// </summary>
    /// <remarks>
    /// Use this comparer for grouping or dictionary keys. It ignores the answer, observation identifier and times.
    /// Its hash codes are local to the current process. Use <see cref="ObservationComparer.Measurement"/> for sorting.
    /// </remarks>
    public static IEqualityComparer<IObservation> Measurement => ObservationEqualityComparer<IObservation>.Measurement;
}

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
    /// Compares observations by <see cref="IObservation.MeasureId"/> and <see cref="IObservation.Parameter"/>.
    /// </summary>
    /// <remarks>
    /// Uses the same equality and process-local hash codes as
    /// <see cref="ObservationEqualityComparer.Measurement"/>.
    /// </remarks>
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
                : ObservationEqualityComparer.HashMeasurement(obj.MeasureId, obj.Parameter);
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
    /// Use this comparer for grouping or dictionary keys. It ignores the observation identifier, answer
    /// and times. Two observations without parameters match when their measure identifiers match.
    /// <para>
    /// Hash codes are local to the current process. Use <see cref="Observation.GetRepeatableHashCode"/>
    /// for a repeatable hash of a full observation and <see cref="ObservationComparer.Measurement"/> for sorting.
    /// </para>
    /// </remarks>
    public static IEqualityComparer<IObservation> Measurement => ObservationEqualityComparer<IObservation>.Measurement;

    // Use the same hash for typed and boxed parameters without boxing the typed value.
    internal static int HashMeasurement<TParam>(MeasureId measureId, TParam parameter)
    {
        return HashCode.Combine(measureId, parameter);
    }
}

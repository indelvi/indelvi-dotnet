// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Provides <see cref="IComparer{T}"/> implementations for <see cref="IObservation"/>.
/// </summary>
public abstract class ObservationComparer : Comparer<IObservation>
{
    /// <summary>
    /// A comparer that orders observations by measurement: first by <see cref="IObservation.MeasureId"/>,
    /// then by <see cref="IObservation.Parameter"/>, then by <see cref="IObservation.Parameter2"/>.
    /// </summary>
    /// <remarks>
    /// Parameters of the same type are ordered by integer or ordinal text identifier for
    /// <see cref="IObservationParameter"/>, or otherwise by <see cref="IComparable"/>.
    /// If the order cannot distinguish unequal parameters, comparison throws
    /// <see cref="InvalidOperationException"/>. Use a custom comparer for those measurements.
    /// </remarks>
    public static ObservationComparer Measurement { get; } = new MeasurementComparer();

    private class MeasurementComparer : ObservationComparer
    {
        public override int Compare(IObservation? x, IObservation? y)
        {
            if (x is null)
            {
                return y is null ? 0 : -1;
            }

            if (y is null)
            {
                return 1;
            }

            var c = x.MeasureId.ToUInt64().CompareTo(y.MeasureId.ToUInt64());
            if (c != 0)
            {
                return c;
            }

            c = CompareParameter(x.Parameter, y.Parameter);
            if (c != 0)
            {
                return c;
            }

            return CompareParameter(x.Parameter2, y.Parameter2);
        }

        private static int CompareParameter(object? x, object? y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x is null)
            {
                return -1;
            }

            if (y is null)
            {
                return 1;
            }

            if (Equals(x, y))
            {
                return 0;
            }

            var xType = x.GetType();
            var yType = y.GetType();

            int order;
            if (xType != yType)
            {
                order = string.CompareOrdinal(xType.AssemblyQualifiedName, yType.AssemblyQualifiedName);
            }
            else if (x is IObservationParameter left && y is IObservationParameter right)
            {
                order = left.ParameterType != right.ParameterType
                    ? left.ParameterType.CompareTo(right.ParameterType)
                    : left.ParameterType switch
                    {
                        MeasurementParameterType.Integer => left.GetIntegerId().CompareTo(right.GetIntegerId()),
                        MeasurementParameterType.Text => left.GetTextId().SequenceCompareTo(right.GetTextId()),
                        _ => 0
                    };
            }
            else
            {
                order = x switch
                {
                    string text => string.CompareOrdinal(text, (string)y),
                    IComparable comparable => comparable.CompareTo(y),
                    _ => 0
                };
            }

            return order != 0
                ? order
                : throw new InvalidOperationException(
                    $"Cannot order unequal parameters of type '{xType}'. Supply a custom observation comparer.");
        }
    }
}

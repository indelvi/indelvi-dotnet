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
    /// then by <see cref="IObservation.Parameter"/>.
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

            return x is Observation first && y is Observation second
                ? first.CompareParameter(second)
                : CompareParameters(x.Parameter, y.Parameter);
        }
    }

    internal static int CompareParameters(object? x, object? y)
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

        return xType == yType
            ? OrderUnequalParameters(x, y)
            : RequireOrder(string.CompareOrdinal(xType.AssemblyQualifiedName, yType.AssemblyQualifiedName), xType);
    }

    /// <summary>
    /// Orders two unequal parameters of the same type.
    /// </summary>
    /// <remarks>
    /// Each cast to <see cref="IObservationParameter"/> is part of a call, so that the just-in-time compiler
    /// does not box a parameter when <typeparamref name="T"/> is its struct type.
    /// </remarks>
    internal static int OrderUnequalParameters<T>(T x, T y)
        where T : notnull
    {
        int order;
#pragma warning disable IDE0038 // Use pattern matching. A variable of the interface type can box the parameter.
        if (x is IObservationParameter)
#pragma warning restore IDE0038
        {
            var xType = ((IObservationParameter)x).ParameterType;
            var yType = ((IObservationParameter)y).ParameterType;
            order = xType != yType
                ? xType.CompareTo(yType)
                : xType switch
                {
                    MeasurementParameterType.Integer =>
                        ((IObservationParameter)x).GetIntegerId().CompareTo(((IObservationParameter)y).GetIntegerId()),
                    MeasurementParameterType.Text =>
                        ((IObservationParameter)x).GetTextId().SequenceCompareTo(((IObservationParameter)y).GetTextId()),
                    _ => 0
                };
        }
        else
        {
            order = x switch
            {
                string text => string.CompareOrdinal(text, (string)(object)y),
                IComparable comparable => comparable.CompareTo(y),
                _ => 0
            };
        }

        return RequireOrder(order, x.GetType());
    }

    private static int RequireOrder(int order, Type type)
    {
        return order != 0
            ? order
            : throw new InvalidOperationException(
                $"Cannot order unequal parameters of type '{type}'. Supply a custom observation comparer.");
    }
}

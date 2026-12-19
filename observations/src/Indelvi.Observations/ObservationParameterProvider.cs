// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Resolves the integer or text identifier of an observation parameter of type <typeparamref name="TParam"/>,
/// which implements <see cref="IObservationParameter"/>.
/// </summary>
/// <typeparam name="TParam">The parameter type.</typeparam>
public sealed class ObservationParameterProvider<TParam>
    where TParam : struct, IEquatable<TParam>
{
    /// <summary>
    /// The default singleton instance for <typeparamref name="TParam"/>.
    /// </summary>
    public static readonly ObservationParameterProvider<TParam> Default = new();

    /// <summary>
    /// Returns whether <typeparamref name="TParam"/> is identified by an integer or by text.
    /// </summary>
    /// <param name="param">A parameter value.</param>
    /// <exception cref="InvalidOperationException"><typeparamref name="TParam"/> does not implement
    /// <see cref="IObservationParameter"/>.</exception>
    public MeasurementParameterType GetParameterType(TParam param)
    {
        if (typeof(TParam).IsAssignableTo(typeof(IObservationParameter)))
        {
            return ((IObservationParameter)param).ParameterType;
        }

        return ThrowNotAParameter<MeasurementParameterType>();
    }

    /// <summary>
    /// Returns the integer identifier for <paramref name="param"/>.
    /// </summary>
    /// <param name="param">The parameter value.</param>
    /// <exception cref="InvalidOperationException"><typeparamref name="TParam"/> does not implement
    /// <see cref="IObservationParameter"/>.</exception>
    /// <exception cref="ParameterTypeMismatchException"><typeparamref name="TParam"/> is identified by
    /// text.</exception>
    public ulong GetIntegerId(TParam param)
    {
        if (typeof(TParam).IsAssignableTo(typeof(IObservationParameter)))
        {
            return ((IObservationParameter)param).GetIntegerId();
        }

        return ThrowNotAParameter<ulong>();
    }

    /// <summary>
    /// Returns the text identifier for <paramref name="param"/>.
    /// </summary>
    /// <param name="param">The parameter value.</param>
    /// <exception cref="InvalidOperationException"><typeparamref name="TParam"/> does not implement
    /// <see cref="IObservationParameter"/>.</exception>
    /// <exception cref="ParameterTypeMismatchException"><typeparamref name="TParam"/> is identified by an
    /// integer.</exception>
    public ReadOnlySpan<char> GetTextId(TParam param)
    {
        if (typeof(TParam).IsAssignableTo(typeof(IObservationParameter)))
        {
            return ((IObservationParameter)param).GetTextId();
        }

        return ThrowNotAParameter<char[]>();
    }

    private static T ThrowNotAParameter<T>()
    {
        return ThrowHelper.ThrowInvalidOperationException<T>(
            $"{typeof(TParam).Name} does not implement {nameof(IObservationParameter)}.");
    }
}

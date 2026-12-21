// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// A shape of observation: the <see cref="Observations.MeasureType"/> that is its JSON discriminator, the
/// type of value it carries and, for a parameterized shape, the type of its parameter.
/// </summary>
/// <remarks>
/// <see cref="ObservationShapeRegistry.Default"/> holds the shapes without a parameter. A library that
/// defines a parameter type creates its shapes with <see cref="Create{TValue, TParam}(MeasureType)"/> and
/// adds them with <see cref="ObservationShapeRegistry.WithShapes"/>.
/// </remarks>
public sealed class ObservationShape
{
    private ObservationShape(
        MeasureType measureType,
        Type valueType,
        Type? parameterType,
        Type measureDerivedType,
        Type observationDerivedType)
    {
        MeasureType = measureType;
        ValueType = valueType;
        ParameterType = parameterType;
        MeasureDerivedType = measureDerivedType;
        ObservationDerivedType = observationDerivedType;
    }

    /// <summary>
    /// Gets the measure type, which is the JSON discriminator of the shape's measures and observations.
    /// </summary>
    public MeasureType MeasureType { get; }

    /// <summary>
    /// Gets the type of value that observations of the shape carry.
    /// </summary>
    public Type ValueType { get; }

    /// <summary>
    /// Gets the type of the parameter that qualifies the shape's measures and observations, or
    /// <see langword="null"/> if the shape takes no parameter.
    /// </summary>
    public Type? ParameterType { get; }

    /// <summary>
    /// Gets the closed <see cref="Measure{TValue}"/> or <see cref="Measure{TValue, TParam}"/> type of
    /// the shape.
    /// </summary>
    public Type MeasureDerivedType { get; }

    /// <summary>
    /// Gets the closed <see cref="Observation{TValue}"/> or <see cref="Observation{TValue, TParam}"/>
    /// type of the shape.
    /// </summary>
    public Type ObservationDerivedType { get; }

    /// <summary>
    /// Creates a shape without a parameter.
    /// </summary>
    /// <typeparam name="TValue">The type of value that observations of the shape carry.</typeparam>
    /// <param name="measureType">The measure type that is the shape's JSON discriminator.</param>
    /// <exception cref="ArgumentException"><paramref name="measureType"/> is
    /// <see cref="MeasureType.Unknown"/>, or it is a declared measure type whose observations carry
    /// another kind of value.</exception>
    public static ObservationShape Create<TValue>(MeasureType measureType)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        CheckMeasureType<TValue>(measureType);

        return new ObservationShape(
            measureType,
            typeof(TValue),
            parameterType: null,
            typeof(Measure<TValue>),
            typeof(Observation<TValue>));
    }

    /// <summary>
    /// Creates a shape whose measures and observations are qualified by a parameter.
    /// </summary>
    /// <typeparam name="TValue">The type of value that observations of the shape carry.</typeparam>
    /// <typeparam name="TParam">The type of the parameter. It implements
    /// <see cref="IObservationParameter"/>, so that a store can identify any registered parameter.</typeparam>
    /// <param name="measureType">The measure type that is the shape's JSON discriminator.</param>
    /// <exception cref="ArgumentException"><paramref name="measureType"/> is
    /// <see cref="MeasureType.Unknown"/>, or it is a declared measure type whose observations carry
    /// another kind of value.</exception>
    public static ObservationShape Create<TValue, TParam>(MeasureType measureType)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        CheckMeasureType<TValue>(measureType);

        return new ObservationShape(
            measureType,
            typeof(TValue),
            typeof(TParam),
            typeof(Measure<TValue, TParam>),
            typeof(Observation<TValue, TParam>));
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return ParameterType is null
            ? $"{MeasureType} ({(int)MeasureType}): {ValueType.Name}"
            : $"{MeasureType} ({(int)MeasureType}): {ValueType.Name}, {ParameterType.Name}";
    }

    private static void CheckMeasureType<TValue>(MeasureType measureType)
        where TValue : struct, IObservationValue
    {
        if (measureType == MeasureType.Unknown)
        {
            ThrowHelper.ThrowArgumentException(
                nameof(measureType),
                $"{nameof(MeasureType.Unknown)} is not a measure type of any shape.");
        }

        if (measureType.TryGetValueType(out var declared) && declared != default(TValue).ValueType)
        {
            ThrowHelper.ThrowArgumentException(
                nameof(measureType),
                $"Observations of {measureType} carry {declared} values, and {typeof(TValue).Name} is a "
                + $"{default(TValue).ValueType} value.");
        }
    }
}

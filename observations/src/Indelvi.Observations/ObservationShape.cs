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
/// adds them with <see cref="ObservationShapeRegistry.WithShapes"/>. Each shape uses one of the named
/// <see cref="Observations.MeasureType"/> values, which describes its value type and whether it takes a
/// parameter. A number without a name is rejected.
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
    /// <see cref="MeasureType.Unknown"/> or has no name, or its observations carry another type of value
    /// or a parameter.</exception>
    public static ObservationShape Create<TValue>(MeasureType measureType)
        where TValue : struct, IEquatable<TValue>, IMeasureValue
    {
        CheckMeasureType<TValue>(measureType, hasParameter: false);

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
    /// <see cref="MeasureType.Unknown"/> or has no name, or its observations carry another type of value
    /// or no parameter.</exception>
    public static ObservationShape Create<TValue, TParam>(MeasureType measureType)
        where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        CheckMeasureType<TValue>(measureType, hasParameter: true);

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

    private static void CheckMeasureType<TValue>(MeasureType measureType, bool hasParameter)
        where TValue : struct, IObservationValue
    {
        if (!MeasureTypeShapes.TryGet(measureType, out var valueType, out var parameterized))
        {
            ThrowHelper.ThrowArgumentException(
                nameof(measureType),
                $"{measureType} is not a measure type of any shape. Use one of the named values.");
        }

        if (valueType != typeof(TValue) || parameterized != hasParameter)
        {
            ThrowHelper.ThrowArgumentException(
                nameof(measureType),
                $"Observations of {measureType} carry {valueType.Name} values "
                + $"{(parameterized ? "with" : "without")} a parameter, not {typeof(TValue).Name} values "
                + $"{(hasParameter ? "with" : "without")} one.");
        }
    }
}

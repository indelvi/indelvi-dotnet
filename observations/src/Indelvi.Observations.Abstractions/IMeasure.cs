// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Defines a measure, which gives an observed value its meaning.
/// </summary>
public interface IMeasure
{
    /// <summary>
    /// Gets the identifier of the measure. <see cref="MeasureId.FromUri(System.Uri)"/> derives it from the <see cref="Uri"/>,
    /// unless the definition was created with another.
    /// </summary>
    MeasureId Id { get; }

    /// <summary>
    /// Gets the URI that uniquely identifies the measure.
    /// </summary>
    Uri Uri { get; }

    /// <summary>
    /// Gets the level of measurement of the measure, which is no stronger than its values support.
    /// </summary>
    MeasurementLevel MeasurementLevel { get; }

    /// <summary>
    /// Gets the name of the measure.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets a statement describing what is being measured.
    /// </summary>
    string Statement { get; }

    /// <summary>
    /// The order in which the measure should be displayed.
    /// </summary>
    uint Sequence { get; }

    /// <summary>
    /// Gets the unit of the values as a UCUM code, such as <c>min</c> or <c>kg</c>.
    /// </summary>
    /// <value>
    /// The unit, or <see langword="null"/> when the measure states none. Only a measure at the
    /// interval or ratio level has a unit: below interval a difference means nothing, and at
    /// absolute the unit is fixed. A definition written before measures carried a unit has none.
    /// </value>
    string? Unit { get; }

    /// <summary>
    /// Gets a value indicating whether values add across disjoint parts, as words said or
    /// minutes practiced do. Only these values admit a sum.
    /// </summary>
    /// <value>
    /// <see langword="true"/> only for a measure at the ratio or absolute level; otherwise,
    /// <see langword="false"/>.
    /// </value>
    bool IsExtensive { get; }
}

/// <summary>
/// Defines a measure that produces observations of values of type <typeparamref name="TValue"/>.
/// </summary>
/// <typeparam name="TValue">The type of value observed.</typeparam>
public interface IMeasure<TValue> : IMeasure
    where TValue : struct, IEquatable<TValue>, IObservationValue
{
    /// <summary>
    /// Creates an observation of the specified value with the current time taken from
    /// <see cref="TimeProvider.System"/>.
    /// </summary>
    /// <param name="value">The observed value.</param>
    /// <returns>A new <see cref="IObservation{TValue}"/>.</returns>
    IObservation<TValue> CreateObservation(TValue value)
    {
        return CreateObservation(value, TimeProvider.System);
    }

    /// <summary>
    /// Creates an observation of the specified value with the current time taken from
    /// the specified <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="value">The observed value.</param>
    /// <param name="timeProvider">The <see cref="TimeProvider"/> used to obtain the observation time.</param>
    /// <returns>A new <see cref="IObservation{TValue}"/>.</returns>
    IObservation<TValue> CreateObservation(TValue value, TimeProvider timeProvider);
}

/// <summary>
/// Defines a measure that produces observations of values of type <typeparamref name="TValue"/>
/// with a parameter of type <typeparamref name="TParam"/>.
/// </summary>
/// <typeparam name="TValue">The type of value observed.</typeparam>
/// <typeparam name="TParam">The type of the parameter.</typeparam>
public interface IMeasure<TValue, TParam> : IMeasure
    where TValue : struct, IEquatable<TValue>, IObservationValue
    where TParam : struct, IEquatable<TParam>
{
    /// <summary>
    /// Creates an observation of the specified value and parameter with the current time taken
    /// from <see cref="TimeProvider.System"/>.
    /// </summary>
    /// <param name="parameter">The parameter value.</param>
    /// <param name="value">The observed value.</param>
    /// <returns>A new <see cref="IObservation{TValue, TParam}"/>.</returns>
    IObservation<TValue, TParam> CreateObservation(TParam parameter, TValue value)
    {
        return CreateObservation(parameter, value, TimeProvider.System);
    }

    /// <summary>
    /// Creates an observation of the specified value and parameter with the current time taken
    /// from the specified <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="parameter">The parameter value.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="timeProvider">The <see cref="TimeProvider"/> used to obtain the observation time.</param>
    /// <returns>A new <see cref="IObservation{TValue, TParam}"/>.</returns>
    IObservation<TValue, TParam> CreateObservation(TParam parameter, TValue value, TimeProvider timeProvider);
}

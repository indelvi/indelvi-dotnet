// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// An observation records a value observed and the time of the observation, the meaning of which
/// is defined by a measure and, optionally, a parameter.
/// </summary>
public interface IObservation
{
    /// <summary>
    /// Gets the identifier for this observation.
    /// </summary>
    [JsonPropertyName("i")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    ObservationId Id { get; }

    /// <summary>
    /// Gets the identifier of the measure that defines the meaning of the observation.
    /// </summary>
    [JsonPropertyName("m")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    MeasureId MeasureId { get; }

    /// <summary>
    /// Gets the time of the observation.
    /// </summary>
    [JsonPropertyName("t")]
    [JsonConverter(typeof(UnixTimeMillisecondsJsonConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    DateTimeOffset Time { get; }

    /// <summary>
    /// Gets the recording time, or <see langword="null"/> when the observation was recorded
    /// at the time it was made.
    /// </summary>
    [JsonPropertyName("r")]
    [JsonConverter(typeof(UnixTimeMillisecondsJsonConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    DateTimeOffset? Recorded => null;

    /// <summary>
    /// Returns a hash code for the measure and any parameter, which can be used to group
    /// observations of the same measurement. It excludes <see cref="Value"/> and <see cref="Time"/>.
    /// </summary>
    int GetMeasurementHashCode();

    /// <summary>
    /// Gets the observed value.
    /// </summary>
    [JsonPropertyName("v")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    object Value { get; }

    /// <summary>
    /// Gets the parameter associated with the observation, if any.
    /// </summary>
    [JsonPropertyName("p")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    object? Parameter { get; }

    /// <summary>
    /// Converts the observed value to a <see cref="double"/>.
    /// </summary>
    double ConvertValueToDouble();

    /// <summary>
    /// Converts the observed value to a <see cref="decimal"/>.
    /// </summary>
    decimal ConvertValueToDecimal();
}

/// <summary>
/// An observation that records a value observed and the time of the observation, the meaning of which
/// is defined by a measure.
/// </summary>
/// <remarks>
/// For example, a <see cref="Binary"/> value can answer "[subject] can sit unsupported".
/// </remarks>
// The typed members take the JSON names of the untyped ones that they hide, so that each is written once.
public interface IObservation<out TValue> : IObservation
    where TValue : struct, IEquatable<TValue>, IObservationValue
{
    /// <summary>
    /// Gets the observed value.
    /// </summary>
    [JsonPropertyName("v")]
    [JsonPropertyOrder(1)]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    new TValue Value { get; }
}

/// <summary>
/// An observation that records a value observed and the time of the observation, the meaning of which
/// is defined by a measure and a single parameter.
/// </summary>
/// <remarks>
/// For example, a <see cref="Binary"/> value can answer "[subject] can say [word] independently", where
/// [word] is the parameter.
/// </remarks>
public interface IObservation<out TValue, out TParam> : IObservation
    where TValue : struct, IEquatable<TValue>, IObservationValue
    where TParam : struct, IEquatable<TParam>
{
    /// <summary>
    /// Gets the parameter associated with the observation.
    /// </summary>
    [JsonPropertyName("p")]
    [JsonPropertyOrder(2)]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    new TParam Parameter { get; }

    /// <summary>
    /// Gets the observed value.
    /// </summary>
    [JsonPropertyName("v")]
    [JsonPropertyOrder(1)]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    new TValue Value { get; }
}

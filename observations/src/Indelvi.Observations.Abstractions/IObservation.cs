// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// An observation records a value observed and the time of the observation, the meaning of which
/// is defined by a measure and, optionally, one or two parameters.
/// </summary>
public interface IObservation
{
    /// <summary>
    /// Gets the identifier for this observation.
    /// </summary>
    [JsonPropertyName("i")]
    ObservationId Id { get; }

    /// <summary>
    /// Gets the identifier of the measure that defines the meaning of the observation.
    /// </summary>
    [JsonPropertyName("m")]
    MeasureId MeasureId { get; }

    /// <summary>
    /// Gets the time of the observation.
    /// </summary>
    [JsonPropertyName("t")]
    [JsonConverter(typeof(UnixTimeMillisecondsJsonConverter))]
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
    /// Returns a hash code that incorporates the measure and any parameter(s) of the
    /// observation (excluding <see cref="Value"/> and <see cref="Time"/>), and that may be
    /// used to group or compare observations of the same measurement.
    /// </summary>
    int GetMeasurementHashCode();

    /// <summary>
    /// Gets the observed value.
    /// </summary>
    [JsonPropertyName("v")]
    object Value { get; }

    /// <summary>
    /// Gets the parameter associated with the observation, if any.
    /// </summary>
    [JsonPropertyName("p")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    object? Parameter { get; }

    /// <summary>
    /// Gets the second parameter associated with the observation, if any.
    /// </summary>
    [JsonPropertyName("p2")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    object? Parameter2 { get; }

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
/// An example of this type of measure is a yes/no measure of "[subject] can sit unsupported".
/// </remarks>
public interface IObservation<out TValue> : IObservation
    where TValue : struct, IEquatable<TValue>, IObservationValue
{
    /// <summary>
    /// Gets the observed value.
    /// </summary>
    new TValue Value { get; }
}

/// <summary>
/// An observation that records a value observed and the time of the observation, the meaning of which
/// is defined by a measure and a single parameter.
/// </summary>
/// <remarks>
/// An example of this type of measure is a yes/no measure of "[subject] can say [word] independently"
/// (where [word] is the parameter value).
/// </remarks>
public interface IObservation<out TValue, out TParam> : IObservation
    where TValue : struct, IEquatable<TValue>, IObservationValue
    where TParam : struct, IEquatable<TParam>
{
    /// <summary>
    /// Gets the parameter associated with the observation.
    /// </summary>
    new TParam Parameter { get; }

    /// <summary>
    /// Gets the observed value.
    /// </summary>
    new TValue Value { get; }
}

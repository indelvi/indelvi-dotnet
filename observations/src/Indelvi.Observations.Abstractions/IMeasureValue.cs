// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// A value that a measure can record without a parameter.
/// </summary>
/// <remarks>
/// The recording model supports <see cref="Binary"/>, <see cref="BehaviorFrequency"/>,
/// <see cref="Count"/>, <see cref="Amount"/>, <see cref="SpeechClarity"/> and <see cref="Completeness"/>.
/// Implementing this interface does not register a new <see cref="MeasureType"/>.
/// Use <see cref="IObservationValue"/> for numeric conversions that also accept other values.
/// </remarks>
public interface IMeasureValue : IObservationValue
{
}

/// <summary>
/// A value that a measure can also record with a parameter.
/// </summary>
/// <remarks>
/// The supported values are <see cref="Binary"/>, <see cref="BehaviorFrequency"/>,
/// <see cref="SpeechClarity"/> and <see cref="Completeness"/>.
/// </remarks>
public interface IParameterizedMeasureValue : IMeasureValue
{
}

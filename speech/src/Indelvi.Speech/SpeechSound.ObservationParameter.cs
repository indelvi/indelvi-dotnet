// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Indelvi.Observations;

namespace Indelvi.Speech;

// Identifies an observation parameter by its text.
public readonly partial struct SpeechSound : IObservationParameter
{
    MeasurementParameterType IObservationParameter.ParameterType => MeasurementParameterType.Text;

    ulong IObservationParameter.GetIntegerId()
    {
        return IObservationParameter.ThrowParameterMismatchException<ulong>();
    }

    ReadOnlySpan<char> IObservationParameter.GetTextId()
    {
        return AsCharSpan();
    }
}

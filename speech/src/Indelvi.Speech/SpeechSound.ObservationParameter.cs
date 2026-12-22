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
        // An identifier must not be empty. This is the exception that callers handle when a parameter has no
        // identifier of the type they ask for.
        if (IsEmpty)
        {
            throw new ParameterTypeMismatchException("An empty speech sound has no text identifier.");
        }

        return AsCharSpan();
    }
}

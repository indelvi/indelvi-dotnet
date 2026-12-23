// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Indelvi.Observations;

namespace Indelvi.Language;

// Identifies an observation parameter by its integer value.
public readonly partial struct SentenceMeaningId : IObservationParameter
{
    MeasurementParameterType IObservationParameter.ParameterType => MeasurementParameterType.Integer;

    ulong IObservationParameter.GetIntegerId()
    {
        return (ulong)this;
    }

    ReadOnlySpan<char> IObservationParameter.GetTextId()
    {
        return IObservationParameter.ThrowParameterMismatchException<char[]>();
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

internal readonly record struct TextParameter(string Id) : IObservationParameter
{
    public MeasurementParameterType ParameterType => MeasurementParameterType.Text;
    public ulong GetIntegerId()
    {
        throw new NotSupportedException();
    }

    public ReadOnlySpan<char> GetTextId()
    {
        return Id;
    }
}

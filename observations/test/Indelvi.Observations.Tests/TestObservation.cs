// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

internal sealed record TestObservation(MeasureId MeasureId, object? Parameter)
    : IObservation
{
    public ObservationId Id => new(1);
    public DateTimeOffset Time => default;
    public object Value => false;

    public double ConvertValueToDouble()
    {
        return 0;
    }

    public decimal ConvertValueToDecimal()
    {
        return 0;
    }
}

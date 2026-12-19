// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

internal sealed record TestObservation(MeasureId MeasureId, object? Parameter, object? Parameter2 = null, int Hash = 0)
    : IObservation
{
    public ObservationId Id => new(1);
    public DateTimeOffset Time => default;
    public object Value => false;
    public int GetMeasurementHashCode() => Hash;
    public double ConvertValueToDouble() => 0;
    public decimal ConvertValueToDecimal() => 0;
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json.Serialization;
using Axiotypic.Values.Primitives.Hashing;

namespace Indelvi.Observations;

internal readonly record struct TestParameter : IObservationParameter, IRepeatableHash64
{
    public const MeasureType BinaryMeasureType = MeasureType.BinaryWord;

    [JsonConstructor]
    public TestParameter(ulong value)
    {
        Value = value;
    }

    public ulong Value { get; }

    MeasurementParameterType IObservationParameter.ParameterType => MeasurementParameterType.Integer;

    ulong IObservationParameter.GetIntegerId()
    {
        return Value;
    }

    ReadOnlySpan<char> IObservationParameter.GetTextId()
    {
        return IObservationParameter.ThrowParameterMismatchException<char[]>();
    }

    public ulong GetRepeatableHashCode()
    {
        return Value;
    }
}

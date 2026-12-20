// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;

namespace Indelvi.Observations;

internal sealed record ValueCodec<TValue, TStored>(Func<TValue, TStored> Encode, Func<TStored, TValue> Decode);

/// <summary>A plain measure validated against a catalogue and a wire shape.</summary>
public sealed class RegisteredMeasure<TValue, TStored>
    where TValue : struct, IEquatable<TValue>, IObservationValue
    where TStored : notnull
{
    internal RegisteredMeasure(Measure<TValue> measure, VariableDefinition<TStored> variable,
        string procedureKey, ObservationShape shape, ValueCodec<TValue, TStored> codec)
    {
        Measure = measure;
        Variable = variable;
        ProcedureKey = procedureKey;
        Shape = shape;
        Codec = codec;
    }

    /// <summary>The local typed factory.</summary>
    public Measure<TValue> Measure { get; }

    /// <summary>The shared stored representation.</summary>
    public VariableDefinition<TStored> Variable { get; }

    /// <summary>The versioned procedure identifier.</summary>
    public string ProcedureKey { get; }

    /// <summary>The validated compact JSON shape.</summary>
    public ObservationShape Shape { get; }

    internal ValueCodec<TValue, TStored> Codec { get; }
}

/// <summary>A parameterised measure validated against a catalogue and a wire shape.</summary>
public sealed class RegisteredMeasure<TValue, TParam, TStored>
    where TValue : struct, IEquatable<TValue>, IObservationValue
    where TParam : struct, IEquatable<TParam>, IObservationParameter
    where TStored : notnull
{
    internal RegisteredMeasure(Measure<TValue, TParam> measure, VariableDefinition<TStored> variable,
        string procedureKey, ObservationShape shape, TargetCodec<TParam> target, ValueCodec<TValue, TStored> codec)
    {
        Measure = measure;
        Variable = variable;
        ProcedureKey = procedureKey;
        Shape = shape;
        Target = target;
        Codec = codec;
    }

    /// <summary>The local typed factory.</summary>
    public Measure<TValue, TParam> Measure { get; }

    /// <summary>The shared stored representation.</summary>
    public VariableDefinition<TStored> Variable { get; }

    /// <summary>The versioned procedure identifier.</summary>
    public string ProcedureKey { get; }

    /// <summary>The validated compact JSON shape.</summary>
    public ObservationShape Shape { get; }

    /// <summary>The reversible mapping for the typed target.</summary>
    public TargetCodec<TParam> Target { get; }

    internal ValueCodec<TValue, TStored> Codec { get; }
}

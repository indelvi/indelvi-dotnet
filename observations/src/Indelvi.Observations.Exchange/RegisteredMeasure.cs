// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

internal sealed record ValueCodec<TValue, TStored>(Func<TValue, TStored> Encode, Func<TStored, TValue> Decode);

/// <summary>A plain measure validated against a catalog and a wire shape.</summary>
public sealed class RegisteredMeasure<TValue, TStored> : IExchangeRegistration
    where TValue : struct, IEquatable<TValue>, IMeasureValue
    where TStored : notnull
{
    internal RegisteredMeasure(Measure<TValue> measure, VariableDefinition<TStored> variable,
        string procedureKey, ObservationShape shape, ValueCodec<TValue, TStored> codec, AggregationRule aggregation)
    {
        Measure = measure;
        Variable = variable;
        ProcedureKey = procedureKey;
        Shape = shape;
        Codec = codec;
        Definitions = new(variable);
        Aggregation = aggregation;
    }

    /// <summary>The local typed factory.</summary>
    public Measure<TValue> Measure { get; }

    /// <summary>The shared stored representation.</summary>
    public VariableDefinition<TStored> Variable { get; }

    /// <summary>The versioned procedure identifier.</summary>
    public string ProcedureKey { get; }

    /// <summary>The declared aggregation protocol for this registration.</summary>
    public AggregationRule Aggregation { get; }

    /// <summary>The validated compact JSON shape.</summary>
    public ObservationShape Shape { get; }

    internal ValueCodec<TValue, TStored> Codec { get; }

    internal DefinitionMatcher<TStored> Definitions { get; }

    Measure IExchangeRegistration.Measure => Measure;
    IVariableDefinition IExchangeRegistration.Variable => Variable;
    string? IExchangeRegistration.TargetScheme => null;
    MeasurementParameterType? IExchangeRegistration.TargetKind => null;

    Observation? IExchangeRegistration.Import(Shared.IObservationBatch batch, int index, ExchangeScope scope,
        out AssessmentIssue? issue)
    {
        return ObservationExchange.TryImport(this, ((Shared.ObservationBatch<TStored>)batch)[index], scope,
            out var imported, out issue) ? imported.Local : null;
    }

    IExportBuffer IExchangeRegistration.CreateBuffer()
    {
        return new ExportBuffer<Observation<TValue>, TStored>(Variable, (row, scope) =>
        {
            _ = ObservationExchange.TryExport(this, row, scope, out var shared, out var issue);
            return (shared, issue);
        });
    }
}

/// <summary>A parameterized measure validated against a catalog and a wire shape.</summary>
public sealed class RegisteredMeasure<TValue, TParam, TStored> : IExchangeRegistration
    where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue
    where TParam : struct, IEquatable<TParam>, IObservationParameter
    where TStored : notnull
{
    internal RegisteredMeasure(Measure<TValue, TParam> measure, VariableDefinition<TStored> variable,
        string procedureKey, ObservationShape shape, TargetCodec<TParam> target,
        ValueCodec<TValue, TStored> codec, AggregationRule aggregation)
    {
        Measure = measure;
        Variable = variable;
        ProcedureKey = procedureKey;
        Shape = shape;
        Target = target;
        Codec = codec;
        Definitions = new(variable);
        Aggregation = aggregation;
    }

    /// <summary>The local typed factory.</summary>
    public Measure<TValue, TParam> Measure { get; }

    /// <summary>The shared stored representation.</summary>
    public VariableDefinition<TStored> Variable { get; }

    /// <summary>The versioned procedure identifier.</summary>
    public string ProcedureKey { get; }

    /// <summary>The declared aggregation protocol for this registration.</summary>
    public AggregationRule Aggregation { get; }

    /// <summary>The validated compact JSON shape.</summary>
    public ObservationShape Shape { get; }

    /// <summary>The reversible mapping for the typed target.</summary>
    public TargetCodec<TParam> Target { get; }

    internal ValueCodec<TValue, TStored> Codec { get; }

    internal DefinitionMatcher<TStored> Definitions { get; }

    Measure IExchangeRegistration.Measure => Measure;
    IVariableDefinition IExchangeRegistration.Variable => Variable;
    string? IExchangeRegistration.TargetScheme => Target.Scheme;
    MeasurementParameterType? IExchangeRegistration.TargetKind => Target.Kind;

    Observation? IExchangeRegistration.Import(Shared.IObservationBatch batch, int index, ExchangeScope scope,
        out AssessmentIssue? issue)
    {
        return ObservationExchange.TryImport(this, ((Shared.ObservationBatch<TStored>)batch)[index], scope,
            out var imported, out issue) ? imported.Local : null;
    }

    IExportBuffer IExchangeRegistration.CreateBuffer()
    {
        return new ExportBuffer<Observation<TValue, TParam>, TStored>(Variable, (row, scope) =>
        {
            _ = ObservationExchange.TryExport(this, row, scope, out var shared, out var issue);
            return (shared, issue);
        });
    }
}

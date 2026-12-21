// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

// Only a locally validated handle can supply the closed types, value decoder and target codec.
internal interface IExchangeRegistration
{
    Measure Measure { get; }
    IVariableDefinition Variable { get; }
    ObservationShape Shape { get; }
    string ProcedureKey { get; }
    AggregationRule Aggregation { get; }
    string? TargetScheme { get; }
    MeasurementParameterType? TargetKind { get; }
    Observation? Import(Shared.IObservationBatch batch, int index, ExchangeScope scope, out AssessmentIssue? issue);
    IExportBuffer CreateBuffer();
}

internal interface IExportBuffer
{
    int Count { get; }
    AssessmentIssue? Append(Observation row, ExchangeScope scope);
    Shared.IObservationBatch Build();
}

internal sealed class ExportBuffer<TLocal, TStored>(VariableDefinition<TStored> variable,
    Func<TLocal, ExchangeScope, (Shared.Observation<TStored>? Result, AssessmentIssue? Issue)> export)
    : IExportBuffer where TLocal : Observation where TStored : notnull
{
    private readonly List<Shared.Observation<TStored>> _rows = [];

    public int Count => _rows.Count;

    public AssessmentIssue? Append(Observation row, ExchangeScope scope)
    {
        var (result, issue) = export((TLocal)row, scope);
        if (result is not null)
        {
            _rows.Add(result);
        }

        return issue;
    }

    public Shared.IObservationBatch Build()
    {
        return Shared.ObservationBatch.Create(variable, _rows);
    }
}

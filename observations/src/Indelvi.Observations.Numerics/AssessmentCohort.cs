// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Axiotypic.Measurements.Numerics;
using Axiotypic.Observations;

namespace Indelvi.Observations.Numerics;

/// <summary>Selects rows using a trusted registration and an explicit assessment protocol.</summary>
public static class AssessmentCohort
{
    /// <summary>Selects attempts for an untargeted measure.</summary>
    /// <exception cref="ArgumentException">The selection has a target or conflicts with the registration, the batch has another
    /// definition, or copies of one record differ.</exception>
    public static AssessmentCohort<T> Select<TValue, T>(RegisteredMeasure<TValue, T> handle,
        ObservationBatch<T> batch, AssessmentSelection selection)
        where TValue : struct, IEquatable<TValue>, IMeasureValue where T : notnull, IEquatable<T>
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(selection);
        if (selection.TargetKey is not null)
        {
            throw new ArgumentException("A plain measure has no target.", nameof(selection));
        }

        return new(handle.Measure, handle.Aggregation, handle.Variable, handle.ProcedureKey, batch, selection);
    }

    /// <summary>Selects one canonical target using the registered codec.</summary>
    /// <exception cref="ArgumentException">The selection lacks a valid target or conflicts with the registration, the batch has another
    /// definition, or copies of one record differ.</exception>
    public static AssessmentCohort<T> Select<TValue, TParam, T>(RegisteredMeasure<TValue, TParam, T> handle,
        ObservationBatch<T> batch, AssessmentSelection selection)
        where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where T : notnull, IEquatable<T>
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(selection);
        if (selection.TargetKey is not { } target)
        {
            throw new ArgumentException("A targeted measure requires one target.", nameof(selection));
        }

        try
        {
            _ = handle.Target.Decode(target);
        }
        catch (Exception exception) when (
            exception is ArgumentException or FormatException or OverflowException or ParameterTypeMismatchException)
        {
            // The application's decoder can reject an identifier with any of these.
            throw new ArgumentException("The selection has an invalid target.", nameof(selection), exception);
        }

        return new(handle.Measure, handle.Aggregation, handle.Variable, handle.ProcedureKey, batch, selection, handle.Target.Scheme);
    }

    /// <summary>Projects a numeric decimal cohort into doubles while retaining its exact companion.</summary>
    /// <exception cref="ProjectionException">The missing policy does not allow an eligible row that has no value.</exception>
    public static ApproximateProjection ProjectDouble(this AssessmentCohort<decimal> cohort,
        string name, MissingPolicy missingPolicy)
    {
        ArgumentNullException.ThrowIfNull(cohort);
        var exact = cohort.Project(name, missingPolicy);
        var approximate = MeasuredColumn.ProjectDouble(cohort.Source, name, missingPolicy, cohort.Eligibility);
        return new(exact, approximate);
    }
}

/// <summary>An immutable selection over the original batch, before applying a missingness policy.</summary>
public sealed class AssessmentCohort<T> where T : notnull, IEquatable<T>
{
    private readonly AssessmentExclusion?[] _exclusions;

    internal AssessmentCohort(Measure measure, AggregationRule aggregation, VariableDefinition<T> variable,
        string procedure, ObservationBatch<T> batch, AssessmentSelection selection, string? targetScheme = null)
    {
        ArgumentNullException.ThrowIfNull(batch);
        var match = DefinitionCompatibility.Compare(variable, batch.Definition);
        if (!match.HasSameId || !match.HasSameRepresentation)
        {
            throw new ArgumentException("The batch differs from the registered definition.", nameof(batch));
        }

        if (procedure != selection.ProcedureKey ||
            (variable.Metadata.PopulationKey is { } population && population != selection.PopulationKey))
        {
            throw new ArgumentException("The selection conflicts with the procedure or population.", nameof(selection));
        }

        Measure = measure;
        Aggregation = aggregation;
        Source = batch;
        Selection = selection;
        TargetScheme = targetScheme;
        Eligibility = new bool[batch.Count];
        _exclusions = new AssessmentExclusion?[batch.Count];
        var records = new Dictionary<(string Source, string Record), int>(batch.Count);
        for (var i = 0; i < batch.Count; i++)
        {
            var row = batch[i];
            var context = row.Context;
            if (context.SourceKey is { } source && context.RecordKey is { } record &&
                !records.TryAdd((source, record), i))
            {
                if (!RecordedAnswer.IsSame(batch[records[(source, record)]], row))
                {
                    throw new ArgumentException($"Conflicting retransmission at row {i}. Resolve it before analysis.", nameof(batch));
                }

                _exclusions[i] = AssessmentExclusion.Retransmission;
                continue;
            }

            _exclusions[i] = !selection.CaseKeys.Contains(context.CaseKey) ? AssessmentExclusion.OtherCase
                : context.ProcedureKey != procedure ? AssessmentExclusion.OtherProcedure
                : context.TargetKey != selection.TargetKey ? AssessmentExclusion.OtherTarget
                : !selection.IsEligible(context) ? AssessmentExclusion.Ineligible
                : null;
            Eligibility[i] = _exclusions[i] is null;
        }
    }

    /// <summary>The local measure that supplied the protocol.</summary>
    public Measure Measure { get; }

    /// <summary>The aggregation rule declared on the binding.</summary>
    public AggregationRule Aggregation { get; }

    /// <summary>All answers, including missing and excluded rows.</summary>
    public ObservationBatch<T> Source { get; }

    /// <summary>The expected cases, target and protocol.</summary>
    public AssessmentSelection Selection { get; }

    internal string? TargetScheme { get; }
    internal bool[] Eligibility { get; }

    /// <summary>The protocol exclusion at an original index, or null if eligible.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sourceIndex"/> is outside the source batch.</exception>
    public AssessmentExclusion? ExclusionAt(int sourceIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sourceIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(sourceIndex, _exclusions.Length);
        return _exclusions[sourceIndex];
    }

    /// <summary>Projects the original batch using one eligibility bit per source position.</summary>
    /// <exception cref="ProjectionException">The missing policy does not allow an eligible row that has no value.</exception>
    public AssessmentProjection<T> Project(string name, MissingPolicy missingPolicy)
    {
        var column = MeasuredColumn.Project(Source, name, missingPolicy, Eligibility);
        var rows = new AssessmentRow[Source.Count];
        var next = 0;
        for (var i = 0; i < Source.Count; i++)
        {
            var retained = next < column.SourceIndices.Count && column.SourceIndices[next] == i;
            rows[i] = new(i, Source[i].Context, Source[i].Reason, retained ? next++ : null,
                retained ? null : _exclusions[i] ?? AssessmentExclusion.Missing);
        }

        return new(this, column, new AssessmentReport(rows));
    }
}

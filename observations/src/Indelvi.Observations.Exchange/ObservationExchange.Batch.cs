// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

public static partial class ObservationExchange
{
    /// <summary>Exports a sequence of plain answers in order. The scope function receives the original index.</summary>
    /// <exception cref="AssessmentIssueException">An answer cannot be exported, or a source reuses a record key for
    /// different answers (<see cref="AssessmentIssueCodes.RecordConflict"/>).
    /// <see cref="AssessmentIssueException.RowIndex"/> identifies the source row.</exception>
    public static Shared.ObservationBatch<TStored> ExportBatch<TValue, TStored>(
        RegisteredMeasure<TValue, TStored> handle, IEnumerable<Observation<TValue>> rows,
        Func<int, ExchangeScope> scopeForRow)
        where TValue : struct, IEquatable<TValue>, IMeasureValue where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(scopeForRow);
        return ExportRows(handle.Variable, rows.Select((row, i) =>
            TryExport(handle, row, scopeForRow(i), out var result, out var issue) ? result : throw AtRow(issue, i)));
    }

    /// <summary>Exports targeted answers without merging repeated attempts or changing their order.</summary>
    /// <exception cref="AssessmentIssueException">An answer cannot be exported, or a source reuses a record key for
    /// different answers (<see cref="AssessmentIssueCodes.RecordConflict"/>).
    /// <see cref="AssessmentIssueException.RowIndex"/> identifies the source row.</exception>
    public static Shared.ObservationBatch<TStored> ExportBatch<TValue, TParam, TStored>(
        RegisteredMeasure<TValue, TParam, TStored> handle, IEnumerable<Observation<TValue, TParam>> rows,
        Func<int, ExchangeScope> scopeForRow)
        where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(scopeForRow);
        return ExportRows(handle.Variable, rows.Select((row, i) =>
            TryExport(handle, row, scopeForRow(i), out var result, out var issue) ? result : throw AtRow(issue, i)));
    }

    private static Shared.ObservationBatch<T> ExportRows<T>(VariableDefinition<T> variable,
        IEnumerable<Shared.Observation<T>> rows) where T : notnull
    {
        var batch = Shared.ObservationBatch.Create(variable, rows);
        var records = new ExchangeRecords();
        for (var i = 0; i < batch.Count; i++)
        {
            if (!records.TryAdd(batch[i]))
            {
                throw AtRow(ExchangeRecords.Conflict(), i);
            }
        }

        return batch;
    }

    private static AssessmentIssueException AtRow(AssessmentIssue issue, int row)
    {
        return new(issue with { Message = $"{issue.Message} The answer is at row {row}." }, row);
    }

    /// <summary>Checks a plain batch against an independent list of expected cases and sources.</summary>
    /// <remarks>A null scope rejects just that row. A record conflict rejects every trusted copy.
    /// An incompatible batch definition rejects the batch.</remarks>
    /// <exception cref="ArgumentException">The batch definition differs from the registered variable.</exception>
    public static BatchImport<Observation<TValue>, TStored> ImportBatch<TValue, TStored>(
        RegisteredMeasure<TValue, TStored> handle, Shared.ObservationBatch<TStored> batch,
        Func<int, ExchangeScope?> scopeForRow)
        where TValue : struct, IEquatable<TValue>, IMeasureValue where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        return ReadRows<Observation<TValue>, TStored>(handle.Variable, batch, scopeForRow, (i, scope) =>
        {
            _ = TryImport(handle, batch[i], scope, out var imported, out var issue);
            return new(i, imported, issue);
        });
    }

    /// <summary>Checks a targeted batch against independent scopes and the registered target codec.</summary>
    /// <remarks>A null scope rejects just that row. A record conflict rejects every trusted copy.
    /// An incompatible batch definition rejects the batch.</remarks>
    /// <exception cref="ArgumentException">The batch definition differs from the registered variable.</exception>
    public static BatchImport<Observation<TValue, TParam>, TStored> ImportBatch<TValue, TParam, TStored>(
        RegisteredMeasure<TValue, TParam, TStored> handle, Shared.ObservationBatch<TStored> batch,
        Func<int, ExchangeScope?> scopeForRow)
        where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        return ReadRows<Observation<TValue, TParam>, TStored>(handle.Variable, batch, scopeForRow, (i, scope) =>
        {
            _ = TryImport(handle, batch[i], scope, out var imported, out var issue);
            return new(i, imported, issue);
        });
    }

    private static BatchImport<TLocal, TStored> ReadRows<TLocal, TStored>(
        VariableDefinition<TStored> variable, Shared.ObservationBatch<TStored> batch,
        Func<int, ExchangeScope?> scopeForRow, Func<int, ExchangeScope, BatchImportRow<TLocal, TStored>> read)
        where TLocal : Observation where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(scopeForRow);
        var match = DefinitionCompatibility.Compare(variable, batch.Definition);
        if (!match.HasSameId || !match.HasSameRepresentation)
        {
            throw new ArgumentException("The batch definition differs from the registered variable.", nameof(batch));
        }

        var records = new ExchangeRecords();
        var scopes = new ExchangeScope?[batch.Count];
        for (var i = 0; i < batch.Count; i++)
        {
            scopes[i] = scopeForRow(i);
            if (scopes[i] is { } scope && scope.Matches(batch[i].Context))
            {
                _ = records.TryAdd(batch[i]);
            }
        }

        var rows = new BatchImportRow<TLocal, TStored>[batch.Count];
        for (var i = 0; i < rows.Length; i++)
        {
            var context = batch[i].Context;
            if (scopes[i] is not { } scope)
            {
                rows[i] = new(i, null, UnknownScope());
            }
            else if (scope.Matches(context) && records.IsConflict(context))
            {
                rows[i] = new(i, null, ExchangeRecords.Conflict());
            }
            else
            {
                rows[i] = read(i, scope);
            }
        }

        return new(batch, rows);
    }

    internal static AssessmentIssue UnknownScope()
    {
        return new(AssessmentIssueCodes.UnknownScope, "context", "No trusted case and source mapping is available for this row.");
    }
}

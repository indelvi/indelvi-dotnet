// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

public static partial class ObservationExchange
{
    /// <summary>Exports a sequence of plain answers in order. The scope function receives the original index.</summary>
    public static Shared.ObservationBatch<TStored> ExportBatch<TValue, TStored>(
        RegisteredMeasure<TValue, TStored> handle, IEnumerable<Observation<TValue>> rows,
        Func<int, ExchangeScope> scopeForRow)
        where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(scopeForRow);
        return Shared.ObservationBatch.Create(handle.Variable, rows.Select((row, i) => Export(handle, row, scopeForRow(i))));
    }

    /// <summary>Exports targeted answers without merging repeated attempts or changing their order.</summary>
    public static Shared.ObservationBatch<TStored> ExportBatch<TValue, TParam, TStored>(
        RegisteredMeasure<TValue, TParam, TStored> handle, IEnumerable<Observation<TValue, TParam>> rows,
        Func<int, ExchangeScope> scopeForRow)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(scopeForRow);
        return Shared.ObservationBatch.Create(handle.Variable, rows.Select((row, i) => Export(handle, row, scopeForRow(i))));
    }

    /// <summary>Checks a plain batch against an independent list of expected cases and sources.</summary>
    /// <remarks>A null scope rejects just that row. An incompatible batch definition rejects the batch.</remarks>
    public static BatchImport<Observation<TValue>, TStored> ImportBatch<TValue, TStored>(
        RegisteredMeasure<TValue, TStored> handle, Shared.ObservationBatch<TStored> batch,
        Func<int, ExchangeScope?> scopeForRow)
        where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        return ReadRows<Observation<TValue>, TStored>(handle.Variable, batch, scopeForRow, (i, scope) =>
        {
            TryImport(handle, batch[i], scope, out var imported, out var issue);
            return new(i, imported, issue);
        });
    }

    /// <summary>Checks a targeted batch against independent scopes and the registered target codec.</summary>
    /// <remarks>A null scope rejects just that row. An incompatible batch definition rejects the batch.</remarks>
    public static BatchImport<Observation<TValue, TParam>, TStored> ImportBatch<TValue, TParam, TStored>(
        RegisteredMeasure<TValue, TParam, TStored> handle, Shared.ObservationBatch<TStored> batch,
        Func<int, ExchangeScope?> scopeForRow)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        return ReadRows<Observation<TValue, TParam>, TStored>(handle.Variable, batch, scopeForRow, (i, scope) =>
        {
            TryImport(handle, batch[i], scope, out var imported, out var issue);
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

        var rows = new BatchImportRow<TLocal, TStored>[batch.Count];
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = scopeForRow(i) is { } scope ? read(i, scope) : new(i, null, UnknownScope());
        }

        return new(batch, rows);
    }

    internal static AssessmentIssue UnknownScope() =>
        new("UnknownScope", "context", "No trusted case and source mapping is available for this row.");
}

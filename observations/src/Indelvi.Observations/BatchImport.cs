// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>One source position and either its imported pair or a diagnostic.</summary>
public sealed class BatchImportRow<TLocal, TStored> where TLocal : Observation where TStored : notnull
{
    internal BatchImportRow(int index, ImportedObservation<TLocal, TStored>? imported, AssessmentIssue? issue)
    {
        RowIndex = index;
        Imported = imported;
        Issue = issue;
    }

    /// <summary>Zero-based position in the source batch.</summary>
    public int RowIndex { get; }

    /// <summary>The restored observation and original context when accepted.</summary>
    public ImportedObservation<TLocal, TStored>? Imported { get; }

    /// <summary>Why no compact answer could be restored, if rejected.</summary>
    public AssessmentIssue? Issue { get; }
}

/// <summary>Ordered results of checking a single binding against a complete, unfiltered batch.</summary>
public sealed class BatchImport<TLocal, TStored> where TLocal : Observation where TStored : notnull
{
    internal BatchImport(Shared.ObservationBatch<TStored> source, BatchImportRow<TLocal, TStored>[] rows)
    {
        Source = source;
        Rows = Array.AsReadOnly(rows);
        IssueCounts = AssessmentIssue.CountByCode(rows.Select(row => row.Issue));
        ImportedCount = rows.Count(row => row.Imported is not null);
    }

    /// <summary>The original rows, including missing responses and unsuccessful imports.</summary>
    public Shared.ObservationBatch<TStored> Source { get; }

    /// <summary>One outcome per source index in source order.</summary>
    public ReadOnlyCollection<BatchImportRow<TLocal, TStored>> Rows { get; }

    /// <summary>Number of accepted rows.</summary>
    public int ImportedCount { get; }

    /// <summary>Number of rows without a compact result.</summary>
    public int RejectedCount => Rows.Count - ImportedCount;

    /// <summary>Counts by reason code, without case or record identifiers.</summary>
    public IReadOnlyDictionary<string, int> IssueCounts { get; }
}

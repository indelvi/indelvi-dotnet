// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>One source position in a heterogeneous dataset and its compact answer or rejection.</summary>
public sealed class DatasetImportRow
{
    internal DatasetImportRow(int batchIndex, int rowIndex, Observation? local, AssessmentIssue? issue)
    {
        BatchIndex = batchIndex;
        RowIndex = rowIndex;
        Local = local;
        Issue = issue;
        IsAccepted = (local, issue) switch
        {
            (not null, null) => true,
            (null, not null) => false,
            _ => throw new ArgumentException("Supply either the compact observation or an issue.", nameof(issue)),
        };
    }

    /// <summary>Whether this row has the compact observation. A rejected row has an <see cref="Issue"/>.</summary>
    [MemberNotNullWhen(true, nameof(Local))]
    [MemberNotNullWhen(false, nameof(Issue))]
    public bool IsAccepted { get; }

    /// <summary>Zero-based batch in the original dataset.</summary>
    public int BatchIndex { get; }

    /// <summary>Zero-based row within that batch.</summary>
    public int RowIndex { get; }

    /// <summary>The compact observation, if accepted.</summary>
    public Observation? Local { get; }

    /// <summary>The reason a row was rejected, if any.</summary>
    public AssessmentIssue? Issue { get; }
}

/// <summary>Results of a non-persisting dataset import, with access to every original observation.</summary>
public sealed class DatasetImport
{
    internal DatasetImport(Shared.ObservationDataset source, List<DatasetImportRow> rows)
    {
        Source = source;
        Rows = rows.AsReadOnly();
        ImportedCount = rows.Count(row => row.IsAccepted);
        IssueCounts = AssessmentIssue.CountByCode(rows.Select(row => row.Issue));
    }

    /// <summary>All original batches, including empty batches and missing responses.</summary>
    public Shared.ObservationDataset Source { get; }

    /// <summary>One result per source observation, in batch and row order.</summary>
    public IReadOnlyList<DatasetImportRow> Rows { get; }

    /// <summary>Number of compact observations that could be restored.</summary>
    public int ImportedCount { get; }

    /// <summary>Number of observations that could not be restored.</summary>
    public int RejectedCount => Rows.Count - ImportedCount;

    /// <summary>Counts by reason code, without case or record identifiers.</summary>
    public IReadOnlyDictionary<string, int> IssueCounts { get; }
}

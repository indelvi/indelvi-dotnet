// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>A dry-run decision and the output coordinates for an accepted archive row.</summary>
public sealed class MigrationRow
{
    internal MigrationRow(int sourceIndex, Observation original, Observation? candidate,
        int? batchIndex, int? rowIndex, AssessmentIssue? issue)
    {
        SourceIndex = sourceIndex;
        Original = original;
        Candidate = candidate;
        BatchIndex = batchIndex;
        RowIndex = rowIndex;
        Issue = issue;
        IsAccepted = (candidate, batchIndex, rowIndex, issue) switch
        {
            (not null, not null, not null, null) => true,
            (null, null, null, not null) => false,
            _ => throw new ArgumentException("Supply either the candidate and its coordinates or an issue.", nameof(issue)),
        };
    }

    /// <summary>Whether this row has a candidate and output coordinates. A rejected row has an <see cref="Issue"/>.</summary>
    [MemberNotNullWhen(true, nameof(Candidate), nameof(BatchIndex), nameof(RowIndex))]
    [MemberNotNullWhen(false, nameof(Issue))]
    public bool IsAccepted { get; }

    /// <summary>Zero-based archive position, including rejected rows.</summary>
    public int SourceIndex { get; }

    /// <summary>The unmodified source observation.</summary>
    public Observation Original { get; }

    /// <summary>The proposed compact result after validation and any approved conversion.</summary>
    public Observation? Candidate { get; }

    /// <summary>Zero-based output batch, absent for a rejected row.</summary>
    public int? BatchIndex { get; }

    /// <summary>Zero-based position within the output batch, absent for a rejected row.</summary>
    public int? RowIndex { get; }

    /// <summary>The reason why the source row could not be migrated.</summary>
    public AssessmentIssue? Issue { get; }
}

/// <summary>The complete dry-run report and the proposed dataset of accepted rows.</summary>
public sealed class MigrationPreview
{
    internal MigrationPreview(MigrationPlan plan, List<MigrationRow> rows, Shared.ObservationDataset dataset)
    {
        Plan = plan;
        Rows = rows.AsReadOnly();
        Dataset = dataset;
        AcceptedCount = rows.Count(row => row.IsAccepted);
        IssueCounts = AssessmentIssue.CountByCode(rows.Select(row => row.Issue));
    }

    /// <summary>The source revision and the exact mapping used to create this preview.</summary>
    public MigrationPlan Plan { get; }

    /// <summary>One decision for each original archive position.</summary>
    public IReadOnlyList<MigrationRow> Rows { get; }

    /// <summary>The accepted portable results. The originals remain available in <see cref="Rows"/>.</summary>
    public Shared.ObservationDataset Dataset { get; }

    /// <summary>The number of accepted archive rows.</summary>
    public int AcceptedCount { get; }

    /// <summary>The number of excluded archive rows.</summary>
    public int RejectedCount => Rows.Count - AcceptedCount;

    /// <summary>Counts by rejection code without identifying information.</summary>
    public IReadOnlyDictionary<string, int> IssueCounts { get; }

    /// <summary>Writes a shared dataset and separate binding manifest to distinct, caller-owned streams.</summary>
    /// <remarks>Supply empty destinations alongside the originals. Re-read both files before adopting them.
    /// Explicitly opt in to exporting a subset if there are rejected rows. The streams remain open.
    /// Discard both files if the operation fails or is canceled, because either may be incomplete.</remarks>
    /// <exception cref="ArgumentException">The destinations are the same stream, or one is not writable or not empty.</exception>
    /// <exception cref="InvalidOperationException">There are rejected rows and <paramref name="allowPartial"/> is
    /// <see langword="false"/>.</exception>
    public Task WriteAsync(Stream datasetDestination, Stream manifestDestination, bool allowPartial = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datasetDestination);
        ArgumentNullException.ThrowIfNull(manifestDestination);
        if (ReferenceEquals(datasetDestination, manifestDestination) || !datasetDestination.CanWrite || !manifestDestination.CanWrite)
        {
            throw new ArgumentException("Supply separate writable destinations for the dataset and manifest.");
        }

        if ((datasetDestination.CanSeek && (datasetDestination.Position != 0 || datasetDestination.Length != 0)) ||
            (manifestDestination.CanSeek && (manifestDestination.Position != 0 || manifestDestination.Length != 0)))
        {
            throw new ArgumentException("Use new, empty destinations alongside the archive.");
        }

        if (!allowPartial && RejectedCount != 0)
        {
            throw new InvalidOperationException("Resolve the rejected rows or explicitly allow a partial export.");
        }

        return WriteFilesAsync(datasetDestination, manifestDestination, cancellationToken);
    }

    private async Task WriteFilesAsync(Stream datasetDestination, Stream manifestDestination,
        CancellationToken cancellationToken)
    {
        // Serialize both files first, so an error in either leaves both destinations empty.
        var dataset = new MemoryStream();
        Shared.ObservationJson.WriteDataset(dataset, Dataset);
        var manifest = Plan.Manifest.Serialize();
        await ExchangeStream.WriteAsync(datasetDestination, dataset, cancellationToken).ConfigureAwait(false);
        await ExchangeStream.WriteAsync(manifestDestination, manifest, cancellationToken).ConfigureAwait(false);
    }
}

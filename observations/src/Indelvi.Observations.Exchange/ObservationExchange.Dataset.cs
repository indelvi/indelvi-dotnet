// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

public static partial class ObservationExchange
{
    /// <summary>Verifies a companion manifest and reads a bounded dataset before resolving any local answers.</summary>
    /// <remarks>Both streams remain open. The scope function receives zero-based batch and row indices.</remarks>
    /// <exception cref="System.Text.Json.JsonException">A document is malformed or exceeds a limit, or the manifest
    /// differs from the trusted mapping.</exception>
    /// <exception cref="ArgumentException">The dataset has an unknown or incompatible definition.</exception>
    public static Task<DatasetImport> ImportDatasetAsync(BindingManifest manifest, Stream manifestSource,
        int maxManifestBytes, int maxManifestDepth, Stream datasetSource, Shared.ObservationDatasetLimits limits,
        Func<int, int, ExchangeScope?> scopeForRow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(manifestSource);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxManifestBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxManifestDepth);
        ArgumentNullException.ThrowIfNull(datasetSource);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(scopeForRow);
        return ImportAsync();

        async Task<DatasetImport> ImportAsync()
        {
            await manifest.VerifyAsync(manifestSource, maxManifestBytes, maxManifestDepth, cancellationToken)
                .ConfigureAwait(false);
            var content = await ExchangeStream.ReadAsync(datasetSource, limits.MaxBytes, cancellationToken)
                .ConfigureAwait(false);
            var dataset = Shared.ObservationJson.ReadDataset(content, limits);
            return ImportRows(manifest, dataset, scopeForRow, cancellationToken);
        }
    }

    /// <summary>Validates the entire source catalog and routes each row using an application-selected manifest.</summary>
    /// <remarks>Use <see cref="ImportDatasetAsync"/> for files accompanied by an unverified manifest. An unknown or
    /// incompatible definition is a document error. An unresolved scope or route rejects only that row.
    /// A record conflict rejects all trusted copies across the dataset.</remarks>
    /// <exception cref="ArgumentException">The dataset has an unknown or incompatible definition.</exception>
    public static DatasetImport ImportDataset(BindingManifest manifest, Shared.ObservationDataset dataset,
        Func<int, int, ExchangeScope?> scopeForRow)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(dataset);
        ArgumentNullException.ThrowIfNull(scopeForRow);
        return ImportRows(manifest, dataset, scopeForRow, CancellationToken.None);
    }

    private static DatasetImport ImportRows(BindingManifest manifest, Shared.ObservationDataset dataset,
        Func<int, int, ExchangeScope?> scopeForRow, CancellationToken cancellationToken)
    {
        manifest.Validate(dataset);

        var records = new ExchangeRecords();
        var pending = new List<(int Batch, int Row, Shared.ObservationContext Context, ExchangeScope? Scope)>();
        for (var b = 0; b < dataset.Batches.Count; b++)
        {
            var batch = dataset.Batches[b];
            for (var i = 0; i < batch.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var expected = scopeForRow(b, i);
                var context = IndexRow(batch, i, expected?.SourceKey == manifest.SourceKey ? expected : null, records);
                pending.Add((b, i, context, expected));
            }
        }

        var rows = new List<DatasetImportRow>(pending.Count);
        foreach (var (b, i, context, expected) in pending)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (expected is null)
            {
                rows.Add(new(b, i, null, UnknownScope()));
                continue;
            }

            if (expected.SourceKey != manifest.SourceKey || !expected.Matches(context))
            {
                rows.Add(new(b, i, null, new AssessmentIssue(AssessmentIssueCodes.ScopeMismatch, "context",
                    "The case or source differs from the trusted mapping.")));
                continue;
            }

            if (records.IsConflict(context))
            {
                rows.Add(new(b, i, null, ExchangeRecords.Conflict()));
                continue;
            }

            var batch = dataset.Batches[b];
            var handle = manifest.Resolve(batch.Definition.Id, context, out var issue);
            var local = handle?.Import(batch, i, expected, out issue);
            rows.Add(new(b, i, local, issue));
        }

        return new DatasetImport(dataset, rows);
    }

    // Dispatch only on the closed, portable representations accepted by ObservationDataset.
    private static Shared.ObservationContext IndexRow(Shared.IObservationBatch batch, int index,
        ExchangeScope? expected, ExchangeRecords records)
    {
        return batch switch
        {
            Shared.ObservationBatch<bool> rows => Add(rows[index]),
            Shared.ObservationBatch<byte> rows => Add(rows[index]),
            Shared.ObservationBatch<int> rows => Add(rows[index]),
            Shared.ObservationBatch<ulong> rows => Add(rows[index]),
            Shared.ObservationBatch<decimal> rows => Add(rows[index]),
            Shared.ObservationBatch<string> rows => Add(rows[index]),
            _ => throw new NotSupportedException("Unsupported batch representation."),
        };

        Shared.ObservationContext Add<T>(Shared.Observation<T> row) where T : notnull
        {
            if (expected is not null && expected.Matches(row.Context))
            {
                _ = records.TryAdd(row);
            }

            return row.Context;
        }
    }
}

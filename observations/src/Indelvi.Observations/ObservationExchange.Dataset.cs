// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

public static partial class ObservationExchange
{
    /// <summary>Verifies a companion manifest and reads a bounded dataset before resolving any local answers.</summary>
    /// <remarks>Both streams remain open. The scope function receives zero-based batch and row indices.</remarks>
    public static DatasetImport ImportDataset(BindingManifest manifest, Stream manifestSource, int maxManifestBytes,
        int maxManifestDepth, Stream datasetSource, Shared.ObservationDatasetLimits limits,
        Func<int, int, ExchangeScope?> scopeForRow)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(datasetSource);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(scopeForRow);
        manifest.Verify(manifestSource, maxManifestBytes, maxManifestDepth);
        var dataset = Shared.ObservationJson.ReadDataset(datasetSource, limits);
        return ImportDataset(manifest, dataset, scopeForRow);
    }

    /// <summary>Validates the entire source catalogue and routes each row using an application-selected manifest.</summary>
    /// <remarks>Use the stream overload for files accompanied by an unverified manifest. An unknown or
    /// incompatible definition is a document error. An unresolved scope or route rejects only that row.</remarks>
    public static DatasetImport ImportDataset(BindingManifest manifest, Shared.ObservationDataset dataset,
        Func<int, int, ExchangeScope?> scopeForRow)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(dataset);
        ArgumentNullException.ThrowIfNull(scopeForRow);
        manifest.Validate(dataset.Catalogue);

        var rows = new List<DatasetImportRow>();
        for (int b = 0; b < dataset.Batches.Count; b++)
        {
            var batch = dataset.Batches[b];
            for (int i = 0; i < batch.Count; i++)
            {
                var expected = scopeForRow(b, i);
                if (expected is null)
                {
                    rows.Add(new(b, i, null, UnknownScope()));
                    continue;
                }

                var context = ContextAt(batch, i);
                if (expected.SourceKey != manifest.SourceKey || context.CaseKey != expected.CaseKey ||
                    context.SourceKey != expected.SourceKey)
                {
                    rows.Add(new(b, i, null, new AssessmentIssue("ScopeMismatch", "context",
                        "The case or source differs from the trusted mapping.")));
                    continue;
                }

                var handle = manifest.Resolve(batch.Definition.Id, context, out var issue);
                var local = handle?.Import(batch, i, expected, out issue);
                rows.Add(new(b, i, local, issue));
            }
        }

        return new DatasetImport(dataset, rows);
    }

    // Dispatch only on the closed, portable representations accepted by ObservationDataset.
    private static Shared.ObservationContext ContextAt(Shared.IObservationBatch batch, int index) => batch switch
    {
        Shared.ObservationBatch<bool> rows => rows[index].Context,
        Shared.ObservationBatch<byte> rows => rows[index].Context,
        Shared.ObservationBatch<int> rows => rows[index].Context,
        Shared.ObservationBatch<ulong> rows => rows[index].Context,
        Shared.ObservationBatch<decimal> rows => rows[index].Context,
        Shared.ObservationBatch<string> rows => rows[index].Context,
        _ => throw new NotSupportedException("Unsupported batch representation."),
    };
}

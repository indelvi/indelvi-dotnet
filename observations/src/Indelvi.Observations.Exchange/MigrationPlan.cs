// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Units;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>A snapshot of the decisions for one historical catalog and trusted destination.</summary>
public sealed class MigrationPlan
{
    private readonly OrderedDictionary<MeasureId, MigrationEntry> _entries;

    internal MigrationPlan(BindingManifest manifest, int sourceCatalogRevision, OrderedDictionary<MeasureId, MigrationEntry> entries)
    {
        Manifest = manifest;
        SourceCatalogRevision = sourceCatalogRevision;
        _entries = entries;
        Inventory = Array.AsReadOnly(entries.Values.ToArray());
        StatusCounts = Inventory.CountBy(entry => entry.Status).ToDictionary().AsReadOnly();
    }

    /// <summary>The trusted binding revision and source namespace for the exported dataset.</summary>
    public BindingManifest Manifest { get; }

    /// <summary>The original catalog revision for provenance and rollback.</summary>
    public int SourceCatalogRevision { get; }

    /// <summary>One decision per historical identifier, in first occurrence order.</summary>
    public IReadOnlyList<MigrationEntry> Inventory { get; }

    /// <summary>Number of distinct historical identifiers with each observed disposition.</summary>
    public IReadOnlyDictionary<MigrationStatus, int> StatusCounts { get; }

    /// <summary>Checks each row without persisting answers, assigning identifiers or consulting a clock.</summary>
    /// <remarks>The scope callback uses the original zero-based archive index. Accepted rows remain in
    /// archive order, with a new output batch whenever the registered measure changes. Conflicting
    /// uses of an identifier within this source reject every trusted copy before conversion.</remarks>
    public MigrationPreview DryRun(IEnumerable<Observation> rows, Func<int, ExchangeScope?> scopeForRow)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(scopeForRow);

        // Check original identities before conversion, which can map different measures to the same value.
        // Resolve the scope just once and exclude untrusted rows from the comparison.
        var archive = new List<(Observation Row, ExchangeScope? Scope)>();
        var records = new Dictionary<ObservationId, (string Case, Observation Row)?>();
        foreach (var row in rows)
        {
            if (row is null)
            {
                throw new ArgumentException("An archive row is null.", nameof(rows));
            }

            var scope = scopeForRow(archive.Count);
            archive.Add((row, scope));
            if (scope is null || scope.SourceKey != Manifest.SourceKey)
            {
                continue;
            }

            if (!records.TryAdd(row.Id, (scope.CaseKey, row)) && records[row.Id] is { } first &&
                (first.Case != scope.CaseKey || !first.Row.Equals(row)))
            {
                records[row.Id] = null;
            }
        }

        var results = new List<MigrationRow>(archive.Count);
        var batches = new List<Shared.IObservationBatch>();
        IExchangeRegistration? previous = null;
        IExportBuffer? buffer = null;
        foreach (var (row, scope) in archive)
        {
            var index = results.Count;
            if (scope?.SourceKey == Manifest.SourceKey && records[row.Id] is null)
            {
                results.Add(new(index, row, null, null, null, ExchangeRecords.Conflict()));
                continue;
            }

            var entry = _entries.GetValueOrDefault(row.MeasureId);
            var issue = Check(row, entry, scope, out var candidate);
            if (issue is not null)
            {
                results.Add(new(index, row, null, null, null, issue));
                continue;
            }

            // A failed export must not close the current batch or consume an output position.
            var registration = entry!.Registration!;
            var next = registration == previous ? buffer! : registration.CreateBuffer();
            issue = next.Append(candidate!, scope!);
            if (issue is not null)
            {
                results.Add(new(index, row, null, null, null, issue));
                continue;
            }

            if (registration != previous)
            {
                if (buffer is not null)
                {
                    batches.Add(buffer.Build());
                }

                buffer = next;
                previous = registration;
            }

            results.Add(new(index, row, candidate, batches.Count, next.Count - 1, null));
        }

        if (buffer is not null)
        {
            batches.Add(buffer.Build());
        }

        var dataset = Shared.ObservationDataset.Create(Manifest.Variables, [.. batches]);
        return new(this, results, dataset);
    }

    private AssessmentIssue? Check(Observation original, MigrationEntry? entry, ExchangeScope? scope,
        out Observation? candidate)
    {
        candidate = null;
        if (entry is null || entry.Status == MigrationStatus.Unresolved)
        {
            return new(AssessmentIssueCodes.UnresolvedMeasure, "measure", "The historic definition or its unit is unresolved.");
        }

        if (entry.Status == MigrationStatus.Conflicting)
        {
            return new(AssessmentIssueCodes.DefinitionConflict, "measure", "The historic definition has conflicting interpretations.");
        }

        if (scope is null)
        {
            return ObservationExchange.UnknownScope();
        }

        if (scope.SourceKey != Manifest.SourceKey)
        {
            return new(AssessmentIssueCodes.ScopeMismatch, "context.sourceKey", "The scope belongs to another source.");
        }

        var destination = entry.Registration!;
        if (original.GetType() != destination.Shape.ObservationDerivedType)
        {
            return new(AssessmentIssueCodes.ShapeMismatch, "measure", "The compact shape differs from the registered shape.");
        }

        if (entry.Status == MigrationStatus.Compatible)
        {
            candidate = original;
            return null;
        }

        var input = new DecimalQuantity(((Observation<Amount>)original).Value.GetAmount(), entry.SourceUnit!);
        var handle = (RegisteredMeasure<Amount, decimal>)destination;
        if (!AssessmentRecording.TryConvert(handle, input, out var amount, out var issue))
        {
            return issue;
        }

        candidate = new Observation<Amount>(original.Id, original.Time, original.Recorded,
            destination.Measure.Id, amount);
        return null;
    }
}

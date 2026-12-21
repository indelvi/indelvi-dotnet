// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>Checks source-local record identity across an entire exchange, including heterogeneous batches.</summary>
internal sealed class ExchangeRecords
{
    // Keep the original typed answer to compare missing reasons and context that compact import would lose.
    // A null entry marks an ambiguous key permanently, including copies seen before the conflict.
    private readonly Dictionary<(string Source, string Record), object?> _first = [];

    public static AssessmentIssue Conflict() => new("RecordConflict", "context.recordKey",
        "The same source and record key identify different answers.");

    public bool TryAdd<T>(Shared.Observation<T> row) where T : notnull
    {
        var context = row.Context;
        // The normal per-row validation reports an absent key. It cannot identify another record.
        if (context.SourceKey is not { } source || context.RecordKey is not { } record) return true;

        var key = (source, record);
        if (_first.TryAdd(key, row)) return true;
        if (_first[key] is Shared.Observation<T> original && original.Definition.Id == row.Definition.Id &&
            original.Context == context && original.Reason == row.Reason &&
            (!row.HasValue || row.Value.Equals(original.Value)))
        {
            return true;
        }

        _first[key] = null;
        return false;
    }

    public bool IsConflict(Shared.ObservationContext context) =>
        context.SourceKey is { } source && context.RecordKey is { } record &&
        _first.TryGetValue((source, record), out var first) && first is null;

    public static bool Matches(Shared.ObservationContext context, ExchangeScope expected) =>
        context.SourceKey == expected.SourceKey && context.CaseKey == expected.CaseKey;
}

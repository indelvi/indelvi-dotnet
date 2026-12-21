// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

/// <summary>The operations a protocol permits after coverage has been checked.</summary>
public enum AggregationKind
{
    /// <summary>Only descriptive summaries within the measurement scale.</summary>
    Descriptive,
    /// <summary>Sum extensive durations over disjoint sessions.</summary>
    DisjointDurations,
    /// <summary>Pool absolute counts for matched, disjoint trial groups.</summary>
    DisjointTrials,
}

/// <summary>An immutable declaration of how a measure may be aggregated.</summary>
/// <remarks>A rule identifies a protocol. The analysis still needs evidence for the selected rows.</remarks>
public sealed record AggregationRule
{
    private AggregationRule(AggregationKind kind, string? protocolKey)
    {
        Kind = kind;
        ProtocolKey = protocolKey;
    }

    /// <summary>The kind of operation this binding permits.</summary>
    public AggregationKind Kind { get; }

    /// <summary>The versioned protocol that defines a session or trial group, if applicable.</summary>
    public string? ProtocolKey { get; }

    /// <summary>The default rule. This does not authorize totals.</summary>
    public static AggregationRule Descriptive { get; } = new(AggregationKind.Descriptive, null);

    /// <summary>Permits totals over independently verified disjoint sessions.</summary>
    public static AggregationRule DisjointDurations(string protocolKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protocolKey);
        return new(AggregationKind.DisjointDurations, protocolKey);
    }

    /// <summary>Permits pooling counts over independently verified disjoint trial groups.</summary>
    public static AggregationRule DisjointTrials(string protocolKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protocolKey);
        return new(AggregationKind.DisjointTrials, protocolKey);
    }

    internal void Validate(Binding binding)
    {
        if (Kind == AggregationKind.Descriptive)
        {
            return;
        }

        var variable = binding.Variable;
        var suitable = Kind switch
        {
            AggregationKind.DisjointDurations => variable.Scale == MeasurementScale.Ratio &&
                variable.StorageUnit?.Kind == QuantityKind.Duration && variable.ValueType == typeof(decimal),
            AggregationKind.DisjointTrials => variable.Scale == MeasurementScale.Absolute &&
                variable.ValueType == typeof(ulong),
            AggregationKind.Descriptive => false,
            _ => false,
        };
        if (!binding.Measure.IsExtensive || !suitable)
        {
            throw new ArgumentException("The rule requires an extensive measure of the corresponding kind and scale.", nameof(binding));
        }
    }
}

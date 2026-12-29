// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Observations;
using Axiotypic.Values.Units;

namespace Indelvi.Observations.Numerics;

/// <summary>Whether the included results account for the full expected population and coverage.</summary>
public enum CoverageStatus
{
    /// <summary>Some evidence is absent. The result is a subtotal.</summary>
    Partial,
    /// <summary>All expected cases and intervals or trial groups are accounted for.</summary>
    Complete,
}

/// <summary>Expected half-open window for each selected case and evidence for each session.</summary>
public sealed class DurationCoverage
{
    /// <summary>Resolves the interval covered by each source and record key. Unknown intervals cannot be summed.</summary>
    public DurationCoverage(string protocolKey, EffectiveTime window, Func<string, string, EffectiveTime?> intervalFor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protocolKey);
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(intervalFor);
        if (window.IsInstant)
        {
            throw new ArgumentException("Coverage requires an interval.", nameof(window));
        }

        ProtocolKey = protocolKey;
        Window = window;
        IntervalFor = intervalFor;
    }

    /// <summary>The aggregation protocol under which these intervals were established.</summary>
    public string ProtocolKey { get; }

    /// <summary>The expected observation window, including its start and excluding its end.</summary>
    public EffectiveTime Window { get; }

    internal Func<string, string, EffectiveTime?> IntervalFor { get; }
}

/// <summary>A contributing source row and the observation interval verified for it.</summary>
/// <param name="SourceIndex">The zero-based index of the contributing row in the original batch.</param>
/// <param name="Interval">The verified observation interval that covers the reported duration.</param>
public sealed record CoveredSession(int SourceIndex, EffectiveTime Interval);

/// <summary>A checked duration total or subtotal, with the exact projected inputs and coverage evidence.</summary>
public sealed class DurationSummary
{
    internal DurationSummary(AssessmentProjection<decimal> projection, DecimalQuantity total,
        EffectiveTime window, IReadOnlyList<CoveredSession> sessions, CoverageStatus coverage)
    {
        Projection = projection;
        Total = total;
        Window = window;
        Sessions = sessions;
        Coverage = coverage;
    }

    /// <summary>All eligibility and missingness decisions and the exact values summed.</summary>
    public AssessmentProjection<decimal> Projection { get; }

    /// <summary>The sum in the registered storage unit.</summary>
    public DecimalQuantity Total { get; }

    /// <summary>The expected window for each case in the selection.</summary>
    public EffectiveTime Window { get; }

    /// <summary>The source indices and session windows contributing to the sum.</summary>
    public IReadOnlyList<CoveredSession> Sessions { get; }

    /// <summary>The number of present eligible sessions.</summary>
    public int ContributingCount => Sessions.Count;

    /// <summary>Partial if any case, part of the window or eligible response is missing.</summary>
    public CoverageStatus Coverage { get; }
}

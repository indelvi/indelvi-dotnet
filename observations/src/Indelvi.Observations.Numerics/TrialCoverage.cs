// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.Frozen;

namespace Indelvi.Observations.Numerics;

/// <summary>Declares the expected disjoint trial groups and how both procedures identify them.</summary>
public sealed class TrialCoverage
{
    /// <summary>Provides the independent group roster, including groups with no records.</summary>
    public TrialCoverage(string protocolKey, AttemptMap mapping, IEnumerable<AttemptKey> expected)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protocolKey);
        ArgumentNullException.ThrowIfNull(mapping);
        ArgumentNullException.ThrowIfNull(expected);
        var keys = new HashSet<AttemptKey>();
        foreach (var key in expected)
        {
            if (key is null || string.IsNullOrWhiteSpace(key.CaseKey) || string.IsNullOrWhiteSpace(key.Attempt)
                || (key.TargetKey is not null && string.IsNullOrWhiteSpace(key.TargetKey)))
            {
                throw new ArgumentException(
                    "Each group needs a case and an attempt. A target, if supplied, cannot be blank.", nameof(expected));
            }

            if (!keys.Add(key))
            {
                throw new ArgumentException("Duplicate expected trial group.", nameof(expected));
            }
        }

        ProtocolKey = protocolKey;
        Mapping = mapping;
        Expected = keys.ToFrozenSet();
    }

    /// <summary>The disjoint trial protocol shared by both bindings.</summary>
    public string ProtocolKey { get; }

    /// <summary>The success procedure on the left and opportunity procedure on the right.</summary>
    public AttemptMap Mapping { get; }

    /// <summary>All expected case, target and group keys.</summary>
    public IReadOnlySet<AttemptKey> Expected { get; }
}

/// <summary>Paired counts, their denominator, coverage and two different session weightings.</summary>
public sealed class TrialSummary
{
    internal TrialSummary(AssessmentAlignment<ulong, ulong> alignment, IReadOnlyList<AttemptKey> absent,
        ulong successes, ulong opportunities, int count, int empty, decimal fractionSum)
    {
        Alignment = alignment;
        Absent = absent;
        Successes = successes;
        Opportunities = opportunities;
        ContributingCount = count;
        ZeroTrialCount = empty;
        MeanSessionFraction = count == empty ? null : fractionSum / (count - empty);
    }

    /// <summary>Both source positions and any reported missing reasons for each observed group.</summary>
    public AssessmentAlignment<ulong, ulong> Alignment { get; }

    /// <summary>Expected groups with no eligible record from either procedure.</summary>
    public IReadOnlyList<AttemptKey> Absent { get; }

    /// <summary>Checked sum of successes in complete pairs.</summary>
    public ulong Successes { get; }

    /// <summary>Checked sum of opportunities in complete pairs.</summary>
    public ulong Opportunities { get; }

    /// <summary>Number of complete pairs, including known empty sessions.</summary>
    public int ContributingCount { get; }

    /// <summary>Complete groups with no trials. These have no session fraction.</summary>
    public int ZeroTrialCount { get; }

    /// <summary>Successes divided by opportunities, undefined if no trials were observed.</summary>
    public decimal? PooledFraction => Opportunities == 0 ? null : (decimal)Successes / Opportunities;

    /// <summary>Equally weighted mean of nonempty complete session fractions.</summary>
    public decimal? MeanSessionFraction { get; }

    /// <summary>Complete only when every expected group has both counts.</summary>
    public CoverageStatus Coverage => Absent.Count == 0 && ContributingCount == Alignment.Rows.Count && ContributingCount > 0
        ? CoverageStatus.Complete : CoverageStatus.Partial;
}

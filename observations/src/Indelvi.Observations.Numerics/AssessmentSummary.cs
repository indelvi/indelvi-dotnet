// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.Frozen;
using Axiotypic.DataFrames;
using Axiotypic.Measurements;
using Axiotypic.Measurements.Numerics;
using Axiotypic.Values.Units;

namespace Indelvi.Observations.Numerics;

/// <summary>Reductions that require protocol evidence beyond a measurement scale.</summary>
public static class AssessmentSummary
{
    /// <summary>Sums extensive durations after checking the covered intervals independently for each case.</summary>
    /// <remarks>Adjacent intervals are disjoint. Gaps or missing cases yield a subtotal. Unknown,
    /// overlapping and out-of-window sessions are rejected. A value must fit its interval to the nearest
    /// 100 nanoseconds.</remarks>
    /// <exception cref="ArgumentException">The binding does not permit the protocol, or a session is unknown, overlaps
    /// another, falls outside the window or is shorter than its value.</exception>
    public static DurationSummary TotalDuration(AssessmentCohort<decimal> cohort, DurationCoverage coverage)
    {
        ArgumentNullException.ThrowIfNull(cohort);
        ArgumentNullException.ThrowIfNull(coverage);
        if (cohort.Aggregation != AggregationRule.DisjointDurations(coverage.ProtocolKey))
        {
            throw new ArgumentException("The binding does not authorize this duration protocol.", nameof(cohort));
        }

        var projection = cohort.Project("duration", MissingPolicy.Omit);
        var unit = cohort.Source.Definition.StorageUnit!;
        var sessions = new List<CoveredSession>();
        foreach (var index in projection.Column.SourceIndices)
        {
            var row = cohort.Source[index];
            var context = row.Context;
            if (context.SourceKey is not { } source || context.RecordKey is not { } record ||
                coverage.IntervalFor(source, record) is not { End: { } end } interval ||
                interval.Start < coverage.Window.Start || end > coverage.Window.End ||
                (context.Effective is { IsInstant: false } reported && reported != interval))
            {
                throw new ArgumentException($"Missing or inconsistent coverage at source row {index}.", nameof(coverage));
            }

            // Round to a tick, the precision of the interval. Exact conversion fails for a value such as 1/3 h.
            var seconds = UnitConverter.ConvertRounded(new DecimalQuantity(row.Value, unit), KnownUnits.Second,
                7, MidpointRounding.ToEven);
            if (seconds.Amount > (end - interval.Start).Ticks / (decimal)TimeSpan.TicksPerSecond)
            {
                throw new ArgumentException($"Duration exceeds coverage at source row {index}.", nameof(coverage));
            }

            sessions.Add(new(index, interval));
        }

        var complete = projection.Column.MissingCount == 0 && cohort.Selection.CaseKeys.Count > 0;
        var cases = 0;
        foreach (var group in sessions.GroupBy(s => cohort.Source[s.SourceIndex].Context.CaseKey, StringComparer.Ordinal))
        {
            cases++;
            var cursor = coverage.Window.Start;
            foreach (var session in group.OrderBy(s => s.Interval.Start))
            {
                if (session.Interval.Start < cursor)
                {
                    throw new ArgumentException($"Overlapping coverage at source row {session.SourceIndex}.", nameof(coverage));
                }

                if (session.Interval.Start != cursor)
                {
                    complete = false;
                }

                cursor = session.Interval.End!.Value;
            }

            if (cursor != coverage.Window.End)
            {
                complete = false;
            }
        }

        complete &= cases == cohort.Selection.CaseKeys.Count;
        var total = new DecimalQuantity(projection.Column.Values.SumChecked(), unit);
        return new(projection, total, coverage.Window, sessions.AsReadOnly(),
            complete ? CoverageStatus.Complete : CoverageStatus.Partial);
    }

    /// <summary>Pools complete pairs only, retaining incomplete groups and both original indices.</summary>
    /// <exception cref="ArgumentException">The bindings do not permit the protocol, the expected groups do not match the
    /// selections, or a group is unexpected or has more successes than opportunities.</exception>
    /// <exception cref="OverflowException">A pooled count is too large for a <see cref="ulong"/>.</exception>
    public static TrialSummary PoolTrials(AssessmentCohort<ulong> successes, AssessmentCohort<ulong> opportunities,
        TrialCoverage coverage)
    {
        ArgumentNullException.ThrowIfNull(successes);
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(coverage);
        var rule = AggregationRule.DisjointTrials(coverage.ProtocolKey);
        if (successes.Aggregation != rule || opportunities.Aggregation != rule ||
            successes.Measure.Id == opportunities.Measure.Id)
        {
            throw new ArgumentException("Expected distinct success and opportunity measures with the same trial rule.", nameof(coverage));
        }

        var alignment = AssessmentAlignment.Create(successes, opportunities, coverage.Mapping,
            nameof(successes), nameof(opportunities), nameof(coverage));
        if (!successes.Selection.CaseKeys.SetEquals(opportunities.Selection.CaseKeys) ||
            !successes.Selection.CaseKeys.SetEquals(coverage.Expected.Select(k => k.CaseKey)) ||
            coverage.Expected.Any(k => k.TargetKey != successes.Selection.TargetKey))
        {
            throw new ArgumentException("The expected groups must cover the selected cases and target.", nameof(coverage));
        }

        var absent = coverage.Expected.ToHashSet();
        ulong numerator = 0, denominator = 0;
        var fractionSum = 0m;
        int count = 0, empty = 0;
        foreach (var pair in alignment.Rows)
        {
            if (!absent.Remove(pair.Key))
            {
                throw new ArgumentException("Unexpected trial group.", nameof(coverage));
            }

            if (!pair.Complete)
            {
                continue;
            }

            var hits = successes.Source[pair.LeftIndex!.Value].Value;
            var trials = opportunities.Source[pair.RightIndex!.Value].Value;
            if (hits > trials)
            {
                throw new ArgumentException($"Successes exceed trials at source row {pair.LeftIndex}.", nameof(successes));
            }

            numerator = checked(numerator + hits);
            denominator = checked(denominator + trials);
            count++;
            if (trials == 0)
            {
                empty++;
            }
            else
            {
                fractionSum += (decimal)hits / trials;
            }
        }

        return new(alignment, absent.OrderBy(k => k.CaseKey, StringComparer.Ordinal)
            .ThenBy(k => k.Attempt, StringComparer.Ordinal).ToList().AsReadOnly(),
            numerator, denominator, count, empty, fractionSum);
    }

    /// <summary>Returns events per unit of the supplied positive duration exposure.</summary>
    /// <exception cref="ArgumentException"><paramref name="exposure"/> is not a positive duration.</exception>
    /// <exception cref="OverflowException">The rate is too large for a <see cref="decimal"/>.</exception>
    public static decimal Rate(ulong events, DecimalQuantity exposure)
    {
        ArgumentNullException.ThrowIfNull(exposure);
        if (exposure.Unit.Kind != QuantityKind.Duration || exposure.Amount <= 0)
        {
            throw new ArgumentException("A rate requires a positive duration exposure.", nameof(exposure));
        }

        return events / exposure.Amount;
    }

    /// <summary>Unions canonical targets over present qualifying answers for one measure and population.</summary>
    /// <exception cref="ArgumentException">A cohort has no target, or differs from the first in its measure, definition,
    /// procedure, population or cases.</exception>
    public static IReadOnlySet<string> DistinctTargets<T>(IEnumerable<AssessmentCohort<T>> cohorts, Func<T, bool> qualifies)
        where T : notnull, IEquatable<T>
    {
        ArgumentNullException.ThrowIfNull(cohorts);
        ArgumentNullException.ThrowIfNull(qualifies);
        var targets = new HashSet<string>(StringComparer.Ordinal);
        AssessmentCohort<T>? first = null;
        foreach (var cohort in cohorts)
        {
            if (cohort is null)
            {
                throw new ArgumentException("A cohort is null.", nameof(cohorts));
            }

            first ??= cohort;
            var match = DefinitionCompatibility.Compare(first.Source.Definition, cohort.Source.Definition);
            if (!match.HasSameId || !match.HasSameRepresentation || first.TargetScheme != cohort.TargetScheme ||
                cohort.Selection.TargetKey is not { } target || first.Measure.Id != cohort.Measure.Id ||
                first.Selection.ProcedureKey != cohort.Selection.ProcedureKey ||
                first.Selection.PopulationKey != cohort.Selection.PopulationKey ||
                !first.Selection.CaseKeys.SetEquals(cohort.Selection.CaseKeys))
            {
                throw new ArgumentException("Supply targeted cohorts for the same measure and population.", nameof(cohorts));
            }

            for (var i = 0; i < cohort.Source.Count; i++)
            {
                if (cohort.Eligibility[i] && cohort.Source[i].TryGetValue(out var value) && qualifies(value))
                {
                    _ = targets.Add(target);
                    break;
                }
            }
        }

        return targets.ToFrozenSet(StringComparer.Ordinal);
    }
}

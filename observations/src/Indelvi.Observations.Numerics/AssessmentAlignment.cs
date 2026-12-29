// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using Axiotypic.Measurements;
using Axiotypic.Measurements.Numerics;
using Axiotypic.Observations;

namespace Indelvi.Observations.Numerics;

/// <summary>A keyed pair. Null indices indicate absent records, distinct from reported missing results.</summary>
/// <param name="Key">The case, optional target and mapped attempt that identify the pair.</param>
/// <param name="LeftIndex">Zero-based index in the left batch, or null if the left record is absent.</param>
/// <param name="RightIndex">Zero-based index in the right batch, or null if the right record is absent.</param>
/// <param name="LeftMissing">Why the left result is missing, or null if the record has a value or is absent.</param>
/// <param name="RightMissing">Why the right result is missing, or null if the record has a value or is absent.</param>
public sealed record AssessmentMatch(AttemptKey Key, int? LeftIndex, int? RightIndex,
    MissingReason? LeftMissing, MissingReason? RightMissing)
{
    /// <summary>Both procedures supplied an eligible record, possibly with a missing result.</summary>
    public bool Matched => LeftIndex.HasValue && RightIndex.HasValue;

    /// <summary>Both records exist and supplied a value.</summary>
    public bool Complete => Matched && LeftMissing is null && RightMissing is null;
}

/// <summary>Joins two assessment procedures by case, target and an independently mapped attempt.</summary>
public static class AssessmentAlignment
{
    /// <summary>Preserves left order, then appends unmatched right attempts in their original order.</summary>
    /// <remarks>Each side must resolve to at most one eligible row per key.</remarks>
    /// <exception cref="ArgumentException">The procedures, target or population differ, or a row has no attempt or
    /// shares its key with another row on the same side.</exception>
    public static AssessmentAlignment<TLeft, TRight> Create<TLeft, TRight>(AssessmentCohort<TLeft> left,
        AssessmentCohort<TRight> right, AttemptMap mapping)
        where TLeft : notnull, IEquatable<TLeft> where TRight : notnull, IEquatable<TRight>
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        ArgumentNullException.ThrowIfNull(mapping);
        return Create(left, right, mapping, nameof(left), nameof(right), nameof(mapping));
    }

    // Another public method can align its own arguments, so an exception takes the names from the caller.
    internal static AssessmentAlignment<TLeft, TRight> Create<TLeft, TRight>(AssessmentCohort<TLeft> left,
        AssessmentCohort<TRight> right, AttemptMap mapping, string leftArgument, string rightArgument, string mappingArgument)
        where TLeft : notnull, IEquatable<TLeft> where TRight : notnull, IEquatable<TRight>
    {
        if (left.Selection.ProcedureKey != mapping.LeftProcedure || right.Selection.ProcedureKey != mapping.RightProcedure ||
            left.Selection.TargetKey != right.Selection.TargetKey || left.Selection.PopulationKey != right.Selection.PopulationKey)
        {
            throw new ArgumentException("Check both procedures, target and population before aligning.", mappingArgument);
        }

        var first = Index(left, mapping, true, leftArgument, mappingArgument);
        var second = Index(right, mapping, false, rightArgument, mappingArgument);
        var rows = new List<AssessmentMatch>();
        foreach (var (key, i) in first)
        {
            int? other = second.TryGetValue(key, out var j) ? j : null;
            rows.Add(new(key, i, other, left.Source[i].Reason, other.HasValue ? right.Source[j].Reason : null));
        }

        foreach (var (key, j) in second)
        {
            if (!first.ContainsKey(key))
            {
                rows.Add(new(key, null, j, null, right.Source[j].Reason));
            }
        }

        return new(left, right, rows.AsReadOnly());
    }

    private static OrderedDictionary<AttemptKey, int> Index<T>(AssessmentCohort<T> cohort, AttemptMap mapping, bool left,
        string argument, string mappingArgument)
        where T : notnull, IEquatable<T>
    {
        var index = new OrderedDictionary<AttemptKey, int>();
        for (var i = 0; i < cohort.Source.Count; i++)
        {
            if (!cohort.Eligibility[i])
            {
                continue;
            }

            var key = mapping.Resolve(cohort.Source[i].Context, i, left, argument, mappingArgument);
            if (!index.TryAdd(key, i))
            {
                throw new ArgumentException($"Ambiguous attempt at source row {i}. Resolve repeated attempts explicitly.", mappingArgument);
            }
        }

        return index;
    }
}

/// <summary>A common keyed population retaining both original batches and all unmatched positions.</summary>
public sealed class AssessmentAlignment<TLeft, TRight>
    where TLeft : notnull, IEquatable<TLeft> where TRight : notnull, IEquatable<TRight>
{
    internal AssessmentAlignment(AssessmentCohort<TLeft> left, AssessmentCohort<TRight> right,
        IReadOnlyList<AssessmentMatch> rows)
    {
        Left = left;
        Right = right;
        Rows = rows;
    }

    /// <summary>The first cohort, including ineligible source rows.</summary>
    public AssessmentCohort<TLeft> Left { get; }

    /// <summary>The second cohort, including ineligible source rows.</summary>
    public AssessmentCohort<TRight> Right { get; }

    /// <summary>Lookup table for the frame's source indices. Includes unmatched and missing attempts.</summary>
    public IReadOnlyList<AssessmentMatch> Rows { get; }

    /// <summary>Projects matched attempts together. Omit excludes both sides of an incomplete pair.</summary>
    /// <remarks>Each output source index addresses <see cref="Rows"/>. Unmatched attempts are
    /// outside the joint population under every missingness policy.</remarks>
    /// <exception cref="ArgumentException">The two columns would share a name.</exception>
    /// <exception cref="ProjectionException">The missing policy does not allow a matched attempt that has no value on
    /// one side. The exception's source index addresses <see cref="Rows"/>.</exception>
    public MeasuredFrame Project(string leftName, string rightName, MissingPolicy missingPolicy)
    {
        var selected = new bool[Rows.Count];
        for (var i = 0; i < Rows.Count; i++)
        {
            selected[i] = missingPolicy == MissingPolicy.Omit ? Rows[i].Complete : Rows[i].Matched;
        }

        var left = new AlignedValues<TLeft>(Left.Source, Rows, true);
        var right = new AlignedValues<TRight>(Right.Source, Rows, false);
        return MeasuredFrame.Create(MeasuredColumn.Project(left, leftName, missingPolicy, selected),
            MeasuredColumn.Project(right, rightName, missingPolicy, selected));
    }

    private sealed class AlignedValues<T>(ObservationBatch<T> batch, IReadOnlyList<AssessmentMatch> rows, bool left)
        : IMeasuredValues<T> where T : notnull
    {
        public VariableDefinition<T> Definition => batch.Definition;
        public int Count => rows.Count;

        public bool TryGetValue(int index, [MaybeNullWhen(false)] out T value)
        {
            var row = rows[index];
            var position = left ? row.LeftIndex : row.RightIndex;
            if (position.HasValue)
            {
                return batch[position.Value].TryGetValue(out value);
            }

            value = default;
            return false;
        }
    }
}

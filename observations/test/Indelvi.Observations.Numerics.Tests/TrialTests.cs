// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Axiotypic.Measurements.Numerics;
using Axiotypic.Observations;
using Shared = Axiotypic.Observations.Observation;

namespace Indelvi.Observations.Numerics;

public sealed class TrialTests
{
    private const string Hits = "successes";
    private const string Trials = "trials";
    private static readonly AttemptMap s_mapping = new(Hits, Trials, (_, id) => id[1..], (_, id) => id[1..]);

    private static AssessmentCohort<ulong> Counts(string procedure, string[] cases,
        params (string Case, string Group, ulong? Count)[] rows)
    {
        return Counts(procedure, cases, null, rows);
    }

    private static AssessmentCohort<ulong> Counts(string procedure, string[] cases, string? population,
        (string Case, string Group, ulong? Count)[] rows)
    {
        var measure = new Measure<Count>(new Uri("https://example.org/" + procedure), MeasurementLevel.Absolute,
            procedure, "How many?", isExtensive: true);
        var binding = MeasureBinding.AbsoluteCount(measure, new DefinitionId(procedure, 1), procedure)
            .WithAggregation(AggregationRule.DisjointTrials("trials-v1"));
        var handle = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding).Resolve<Count, ulong>(measure.Id);
        var v = handle.Variable;
        var batch = ObservationBatch.Create(v, rows.Select(row =>
        {
            var context = new ObservationContext(row.Case, procedure[0] + row.Group,
                sourceKey: row.Case, procedureKey: procedure);
            return row.Count is ulong count ? Shared.RecordStored(v, context, count)
                : Shared.Missing(v, context, MissingReason.NotCollected);
        }));
        return AssessmentCohort.Select(handle, batch, new(procedure, cases, _ => true, populationKey: population));
    }

    private static TrialCoverage Coverage(params AttemptKey[] keys)
    {
        return new("trials-v1", s_mapping, keys);
    }

    [Fact]
    public void ReversedCaseOrderIsJoinedByKeyBeforeBuildingAFrameOrPooling()
    {
        string[] cases = ["one", "two"];
        var successes = Counts(Hits, cases, ("one", "a", 1), ("two", "a", 9));
        var opportunities = Counts(Trials, cases, ("two", "a", 10), ("one", "a", 2));
        var alignment = AssessmentAlignment.Create(successes, opportunities, s_mapping);
        Assert.Equal([1, 0], alignment.Rows.Select(pair => pair.RightIndex));
        var frame = alignment.Project("hits", "trials", MissingPolicy.Reject);
        Assert.Equal([0, 1], frame.Columns[0].SourceIndices);
        var values = Assert.IsType<ColumnProjection<ulong>>(frame.Columns[1]).Values;
        Assert.Equal(new ulong[] { 2, 10 }, values);
        _ = Assert.Throws<ArgumentException>(() => alignment.Project("hits", "hits.present", MissingPolicy.Preserve));

        var result = AssessmentSummary.PoolTrials(successes, opportunities,
            Coverage(new("one", null, "a"), new("two", null, "a")));
        Assert.Equal(CoverageStatus.Complete, result.Coverage);
        Assert.Equal(10UL, result.Successes);
        Assert.Equal(12UL, result.Opportunities);
        Assert.Equal(10m / 12m, result.PooledFraction);
        Assert.Equal(0.70m, result.MeanSessionFraction);
        Assert.Equal(2, result.ContributingCount);
    }

    [Fact]
    public void MissingUnmatchedAndUnobservedStayDistinctFromZeroTrialsAndZeroSuccesses()
    {
        string[] cases = ["one", "absent"];
        var successes = Counts(Hits, cases, ("one", "a", 0), ("one", "b", 0), ("one", "c", null), ("one", "d", 1));
        var opportunities = Counts(Trials, cases, ("one", "b", 5), ("one", "c", 7), ("one", "a", 0), ("one", "e", 2));
        var result = AssessmentSummary.PoolTrials(successes, opportunities, Coverage(
            new("one", null, "a"), new("one", null, "b"), new("one", null, "c"),
            new("one", null, "d"), new("one", null, "e"), new("absent", null, "f")));
        Assert.Equal(CoverageStatus.Partial, result.Coverage);
        Assert.Equal(2, result.ContributingCount);
        Assert.Equal(1, result.ZeroTrialCount);
        Assert.Equal("absent", Assert.Single(result.Absent).CaseKey);
        Assert.Equal(5UL, result.Opportunities);
        Assert.Equal(0m, result.PooledFraction);
        Assert.Equal(0m, result.MeanSessionFraction);
        var alignment = result.Alignment;
        Assert.Equal(MissingReason.NotCollected, alignment.Rows[2].LeftMissing);
        Assert.True(alignment.Rows[2].Matched);
        Assert.Null(alignment.Rows[3].RightIndex);
        Assert.Null(alignment.Rows[4].LeftIndex);
        var complete = alignment.Project("hits", "trials", MissingPolicy.Omit);
        Assert.All(complete.Columns, c => Assert.Equal([0, 1], c.SourceIndices));
        var retained = alignment.Project("hits", "trials", MissingPolicy.Preserve);
        Assert.All(retained.Columns, c => Assert.Equal([0, 1, 2], c.SourceIndices));
        Assert.False(retained.Columns[0].Present![2]);
        Assert.True(retained.Columns[1].Present![2]);
        Assert.Equal(2, Assert.Throws<ProjectionException>(() =>
            alignment.Project("hits", "trials", MissingPolicy.Reject)).SourceIndex);
    }

    [Fact]
    public void EmptySessionHasNoFractionAndImpossibleCountsFailPerGroup()
    {
        string[] cases = ["one"];
        var none = Counts(Hits, cases, ("one", "a", 0));
        var zero = Counts(Trials, cases, ("one", "a", 0));
        var roster = Coverage(new AttemptKey("one", null, "a"));
        var empty = AssessmentSummary.PoolTrials(none, zero, roster);
        Assert.Equal(CoverageStatus.Complete, empty.Coverage);
        Assert.Null(empty.PooledFraction);
        Assert.Null(empty.MeanSessionFraction);
        var invalid = Counts(Hits, cases, ("one", "a", 1));
        _ = Assert.Throws<ArgumentException>(() => AssessmentSummary.PoolTrials(invalid, zero, roster));
        _ = Assert.Throws<ArgumentException>(() => AssessmentSummary.PoolTrials(none, zero, Coverage(new AttemptKey("one", null, "b"))));
        _ = Assert.Throws<ArgumentException>(() => AssessmentSummary.PoolTrials(none, none, roster));
    }

    [Fact]
    public void EqualPositionsAreInsufficientAndAmbiguousAttemptsAreRejected()
    {
        string[] cases = ["one"];
        var successes = Counts(Hits, cases, ("one", "a", 1), ("one", "b", 2));
        var opportunities = Counts(Trials, cases, ("one", "c", 3), ("one", "d", 2));
        var aligned = AssessmentAlignment.Create(successes, opportunities, s_mapping);
        Assert.Equal(4, aligned.Rows.Count);
        Assert.All(aligned.Rows, pair => Assert.False(pair.Matched));
        Assert.Empty(aligned.Project("s", "t", MissingPolicy.Reject).Columns[0].SourceIndices);
        var ambiguous = new AttemptMap(Hits, Trials, (_, _) => "one", (_, id) => id);
        _ = Assert.Throws<ArgumentException>(() => AssessmentAlignment.Create(successes, opportunities, ambiguous));
        _ = Assert.Throws<ArgumentException>(() => AssessmentAlignment.Create(opportunities, successes, s_mapping));
    }

    [Fact]
    public void PoolingNeedsTwoMeasuresAndARosterForTheSelectedCasesAndTarget()
    {
        string[] cases = ["one", "two"];
        var successes = Counts(Hits, cases, ("one", "a", 1), ("two", "a", 1));
        var opportunities = Counts(Trials, cases, ("one", "a", 2), ("two", "a", 2));
        AttemptKey one = new("one", null, "a"), two = new("two", null, "a");
        Assert.Equal(0.5m, AssessmentSummary.PoolTrials(successes, opportunities, Coverage(one, two)).PooledFraction);

        // The same count on both sides would give a fraction of 1.
        var twice = new TrialCoverage("trials-v1", new AttemptMap(Hits, Hits, (_, id) => id, (_, id) => id),
            [new("one", null, "sa"), new("two", null, "sa")]);
        _ = Assert.Throws<ArgumentException>("coverage", () => AssessmentSummary.PoolTrials(successes, successes, twice));
        var fewer = Counts(Trials, ["one"], ("one", "a", 2));
        _ = Assert.Throws<ArgumentException>("coverage", () => AssessmentSummary.PoolTrials(successes, fewer, Coverage(one, two)));
        _ = Assert.Throws<ArgumentException>("coverage", () => AssessmentSummary.PoolTrials(
            Counts(Hits, cases, ("one", "a", 1)), Counts(Trials, cases, ("one", "a", 2)), Coverage(one)));
        _ = Assert.Throws<ArgumentException>("coverage", () =>
            AssessmentSummary.PoolTrials(successes, opportunities, Coverage(one, two, new("two", "word:1", "b"))));
        _ = Assert.Throws<ArgumentException>("expected", () => Coverage(one, one));

        AttemptKey[] unobserved = [new("two", null, "c"), new("one", null, "d"), new("two", null, "b")];
        var partial = AssessmentSummary.PoolTrials(successes, opportunities, Coverage([one, two, .. unobserved]));
        Assert.Equal([unobserved[1], unobserved[2], unobserved[0]], partial.Absent);
        Assert.Equal(CoverageStatus.Partial, partial.Coverage);
    }

    // Pooling aligns the counts itself, so it must not name the arguments of the alignment.
    [Fact]
    public void PoolingErrorsNameItsOwnArguments()
    {
        string[] cases = ["one"];
        var successes = Counts(Hits, cases, ("one", "a", 1), ("one", "b", 1));
        var opportunities = Counts(Trials, cases, ("one", "a", 2), ("one", "b", 2));
        void Pool(string argument, AttemptMap mapping, AssessmentCohort<ulong>? left = null, AssessmentCohort<ulong>? right = null)
        {
            var coverage = new TrialCoverage("trials-v1", mapping, [new("one", null, "a"), new("one", null, "b")]);
            _ = Assert.Throws<ArgumentException>(argument, () =>
                AssessmentSummary.PoolTrials(left ?? successes, right ?? opportunities, coverage));
        }

        Pool("successes", s_mapping, left: Keyless(successes));
        Pool("opportunities", s_mapping, right: Keyless(opportunities));
        Pool("coverage", new AttemptMap(Hits, Trials, (_, id) => id, (_, _) => " "));
        Pool("coverage", new AttemptMap(Hits, Trials, (_, _) => "same", (_, id) => id));
        Pool("coverage", new AttemptMap(Trials, Hits, (_, id) => id, (_, id) => id));

        static AssessmentCohort<ulong> Keyless(AssessmentCohort<ulong> cohort)
        {
            var (v, procedure) = (cohort.Source.Definition, cohort.Selection.ProcedureKey);
            var binding = MeasureBinding.AbsoluteCount((Measure<Count>)cohort.Measure, v.Id, procedure).WithAggregation(cohort.Aggregation);
            var handle = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding).Resolve<Count, ulong>(binding.Measure.Id);
            var row = Shared.RecordStored(v, new ObservationContext("one", procedureKey: procedure), 1UL);
            return AssessmentCohort.Select(handle, ObservationBatch.Create(v, row), cohort.Selection);
        }
    }

    [Fact]
    public void AlignmentNeedsTheSamePopulation()
    {
        string[] cases = ["one"];
        var successes = Counts(Hits, cases, "school-age", [("one", "a", 1)]);
        _ = Assert.Single(AssessmentAlignment.Create(successes, Counts(Trials, cases, "school-age", [("one", "a", 2)]), s_mapping).Rows);
        _ = Assert.Throws<ArgumentException>("mapping", () =>
            AssessmentAlignment.Create(successes, Counts(Trials, cases, ("one", "a", 2)), s_mapping));
    }

    [Fact]
    public void AlignmentErrorsNameTheCallersArgumentAndTheRow()
    {
        string[] cases = ["one"];
        var successes = Counts(Hits, cases, ("one", "a", 1), ("one", "b", 2));
        var opportunities = Counts(Trials, cases, ("one", "a", 3), ("one", "b", 2));
        var blank = new AttemptMap(Hits, Trials, (_, id) => id, (_, id) => id == "tb" ? " " : id);
        var error = Assert.Throws<ArgumentException>("mapping", () => AssessmentAlignment.Create(successes, opportunities, blank));
        Assert.Contains("source row 1.", error.Message, StringComparison.Ordinal);

        var v = opportunities.Source.Definition;
        var keyless = ObservationBatch.Create(v, Shared.RecordStored(v, new ObservationContext("one", procedureKey: Trials), 2UL));
        var binding = MeasureBinding.AbsoluteCount((Measure<Count>)opportunities.Measure, v.Id, Trials);
        var handle = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding).Resolve<Count, ulong>(binding.Measure.Id);
        var anonymous = AssessmentCohort.Select(handle, keyless, new(Trials, cases, _ => true));
        error = Assert.Throws<ArgumentException>("right", () => AssessmentAlignment.Create(successes, anonymous, s_mapping));
        Assert.Contains("source row 0.", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidTrialGroupsIdentifyTheExpectedCollection()
    {
        _ = Assert.Throws<ArgumentException>("expected", () => Coverage([null!]));
        _ = Assert.Throws<ArgumentException>("expected", () => Coverage(new AttemptKey(" ", null, "a")));
        _ = Assert.Throws<ArgumentException>("expected", () => Coverage(new AttemptKey("one", "", "a")));
        _ = Assert.Throws<ArgumentException>("expected", () => Coverage(new AttemptKey("one", null, " ")));
    }

    [Fact]
    public void CheckedPoolingRefusesToWrapTheDenominator()
    {
        var keys = Enumerable.Range(0, checked((int)(ulong.MaxValue / Count.MaxCountValue) + 1))
            .Select(i => i.ToString(CultureInfo.InvariantCulture)).ToArray();
        var successes = Counts(Hits, ["one"], [.. keys.Select(k => ("one", k, (ulong?)0UL))]);
        var trials = Counts(Trials, ["one"], [.. keys.Select(k => ("one", k, (ulong?)Count.MaxCountValue))]);
        var coverage = Coverage([.. keys.Select(k => new AttemptKey("one", null, k))]);
        _ = Assert.Throws<OverflowException>(() => AssessmentSummary.PoolTrials(successes, trials, coverage));
    }
}

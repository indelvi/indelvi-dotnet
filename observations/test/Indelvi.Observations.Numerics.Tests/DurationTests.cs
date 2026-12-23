// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Measurements;
using Axiotypic.Observations;
using Axiotypic.Values.Units;
using Shared = Axiotypic.Observations.Observation;

namespace Indelvi.Observations.Numerics;

public sealed class DurationTests
{
    private static readonly DateTimeOffset s_start = DateTimeOffset.FromUnixTimeSeconds(1800000000);
    private static readonly AggregationRule s_sessions = AggregationRule.DisjointDurations("session-v1");

    private static MeasureBinding Binding(bool extensive = true)
    {
        var measure = new Measure<Amount>(new Uri("https://example.org/practice"),
            MeasurementLevel.Ratio, "Practice", "How long?", unit: "min", isExtensive: extensive);
        return MeasureBinding.Duration(measure, new DefinitionId("practice", 1), "timer", 240m);
    }

    internal static RegisteredMeasure<Amount, decimal> Duration()
    {
        var binding = Binding().WithAggregation(s_sessions);
        return MeasureCatalog.Create(ObservationShapeRegistry.Default, binding).Resolve<Amount, decimal>(binding.Measure.Id);
    }

    private static EffectiveTime Window(int from, int to)
    {
        return EffectiveTime.During(s_start.AddSeconds(from), s_start.AddSeconds(to));
    }

    private static AssessmentCohort<decimal> SessionsFor(string[] cases, bool missing = false)
    {
        var handle = Duration();
        var v = handle.Variable;
        var first = new ObservationContext("child", "a", sourceKey: "timer1", procedureKey: "timer");
        var last = new ObservationContext("child", "b", sourceKey: "timer2", procedureKey: "timer");
        var batch = ObservationBatch.Create(v, Shared.RecordStored(v, first, 1.5m),
            missing ? Shared.Missing(v, last, MissingReason.NotCollected) : Shared.RecordStored(v, last, 0.5m));
        return AssessmentCohort.Select(handle, batch, new("timer", cases, _ => true));
    }

    [Fact]
    public async Task AggregationIsOptInCheckedAndPartOfTheVerifiedRegistration()
    {
        var plain = Binding();
        var declared = plain.WithAggregation(s_sessions);
        Assert.Equal(AggregationRule.Descriptive, plain.Aggregation);
        Assert.Equal(s_sessions, declared.Aggregation);
        var shapes = ObservationShapeRegistry.Default;
        var plainCatalog = MeasureCatalog.Create(shapes, plain);
        var extended = MeasureCatalog.Create(shapes, declared, plain.WithAggregation(s_sessions));
        _ = Assert.Throws<ArgumentException>(() => MeasureCatalog.Create(shapes, plain, declared));
        _ = Assert.Throws<ArgumentException>("rule", () => Binding(false).WithAggregation(s_sessions));
        _ = Assert.Throws<ArgumentException>("rule", () => plain.WithAggregation(AggregationRule.DisjointTrials("trial")));
        var handle = plainCatalog.Resolve<Amount, decimal>(plain.Measure.Id);
        var cohort = AssessmentCohort.Select(handle, ObservationBatch.Create(handle.Variable), new("timer", ["child"], _ => true));
        _ = Assert.Throws<ArgumentException>(() => AssessmentSummary.TotalDuration(cohort,
            new DurationCoverage("session-v1", Window(0, 120), (_, _) => null)));

        using var mapping = new MemoryStream();
        await BindingManifest.Create(extended, "archive", 1).WriteAsync(mapping, TestContext.Current.CancellationToken);
        mapping.Position = 0;
        _ = await Assert.ThrowsAsync<JsonException>(() => BindingManifest.Create(plainCatalog, "archive", 1).VerifyAsync(mapping, 8192, 8, TestContext.Current.CancellationToken));
        mapping.Position = 0;
        await BindingManifest.Create(extended, "archive", 1).VerifyAsync(mapping, 8192, 8, TestContext.Current.CancellationToken);
        mapping.Position = 0;
        var other = MeasureCatalog.Create(shapes, plain.WithAggregation(AggregationRule.DisjointDurations("other")));
        _ = await Assert.ThrowsAsync<JsonException>(() => BindingManifest.Create(other, "archive", 1).VerifyAsync(mapping, 8192, 8, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void AdjacentPeriodsCoverExactlyTwoMinutesAndRetainBothInputs()
    {
        var cohort = SessionsFor(["child"]);
        var coverage = new DurationCoverage("session-v1", Window(0, 120),
            (source, record) => (source, record) switch
            {
                ("timer1", "a") => Window(0, 90),
                ("timer2", "b") => Window(90, 120),
                _ => null,
            });
        var total = AssessmentSummary.TotalDuration(cohort, coverage);
        Assert.Equal(CoverageStatus.Complete, total.Coverage);
        Assert.Equal(2m, total.Total.Amount);
        Assert.Same(KnownUnits.Minute, total.Total.Unit);
        Assert.Equal(2, total.ContributingCount);
        Assert.Equal([0, 1], total.Sessions.Select(s => s.SourceIndex));
        Assert.Equal(120m, UnitConverter.ConvertExact(total.Total, KnownUnits.Second).Amount);
        Assert.Equal(5m, AssessmentSummary.Rate(10, total.Total));
        _ = Assert.Throws<ArgumentException>(() => AssessmentSummary.Rate(10, new DecimalQuantity(0, KnownUnits.Minute)));
        Assert.Equal(CoverageStatus.Partial, AssessmentSummary.TotalDuration(SessionsFor(["child", "absent"]), coverage).Coverage);
        var partial = AssessmentSummary.TotalDuration(SessionsFor(["child"], missing: true), coverage);
        Assert.Equal(CoverageStatus.Partial, partial.Coverage);
        Assert.Equal(1.5m, partial.Total.Amount);
        Assert.Equal(1, partial.Projection.Column.MissingCount);
        var none = AssessmentSummary.TotalDuration(SessionsFor(["absent"]), coverage);
        Assert.Equal(CoverageStatus.Partial, none.Coverage);
        Assert.Equal(0, none.ContributingCount);
    }

    [Fact]
    public void AnAnswerWithNoExactLengthInSecondsStillAdds()
    {
        // A third of an hour is 1200 s, but no decimal holds a third exactly.
        var measure = new Measure<Amount>(new Uri("https://example.org/hours"),
            MeasurementLevel.Ratio, "Practice", "How long?", unit: "h", isExtensive: true);
        var binding = MeasureBinding.Duration(measure, new DefinitionId("hours", 1), "timer", 24m).WithAggregation(s_sessions);
        var handle = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding).Resolve<Amount, decimal>(measure.Id);
        var context = new ObservationContext("child", "a", sourceKey: "timer1", procedureKey: "timer");
        DurationSummary Total(decimal hours)
        {
            var batch = ObservationBatch.Create(handle.Variable, Shared.RecordStored(handle.Variable, context, hours));
            var cohort = AssessmentCohort.Select(handle, batch, new("timer", ["child"], _ => true));
            return AssessmentSummary.TotalDuration(cohort,
                new DurationCoverage("session-v1", Window(0, 1200), (_, _) => Window(0, 1200)));
        }

        var total = Total(1m / 3m);
        Assert.Equal(1m / 3m, total.Total.Amount);
        Assert.Equal(CoverageStatus.Complete, total.Coverage);

        // 0.3334 h is 1200.24 s, which does not fit.
        _ = Assert.Throws<ArgumentException>("coverage", () => Total(0.3334m));
    }

    [Fact]
    public void GapYieldsASubtotalAndOverlapOrUnverifiedCoverageCannotBeSummed()
    {
        var cohort = SessionsFor(["child"]);
        DurationSummary Summarize(EffectiveTime? second)
        {
            return AssessmentSummary.TotalDuration(cohort,
            new DurationCoverage("session-v1", Window(0, 150), (_, key) => key == "a" ? Window(0, 90) : second));
        }

        Assert.Equal(CoverageStatus.Partial, Summarize(Window(120, 150)).Coverage);
        _ = Assert.Throws<ArgumentException>(() => Summarize(Window(60, 120)));
        _ = Assert.Throws<ArgumentException>(() => Summarize(Window(0, 90)));
        _ = Assert.Throws<ArgumentException>(() => Summarize(Window(90, 100)));
        _ = Assert.Throws<ArgumentException>(() => Summarize(Window(120, 180)));
        _ = Assert.Throws<ArgumentException>(() => Summarize(null));
        _ = Assert.Throws<ArgumentException>(() => Summarize(EffectiveTime.At(s_start)));
        _ = Assert.Throws<ArgumentException>(() => AssessmentSummary.TotalDuration(cohort,
            new DurationCoverage("some-other-rule", Window(0, 150), (_, _) => null)));
    }

    [Fact]
    public void ATotalIsCompleteOnlyWhenSessionsFillTheWindowInAnyOrder()
    {
        static DurationSummary Summarize(AssessmentCohort<decimal> cohort, EffectiveTime window, EffectiveTime first, EffectiveTime? second)
        {
            return AssessmentSummary.TotalDuration(cohort,
                new DurationCoverage("session-v1", window, (_, key) => key == "a" ? first : second));
        }

        var cohort = SessionsFor(["child"]);
        Assert.Equal(CoverageStatus.Complete, Summarize(cohort, Window(0, 120), Window(30, 120), Window(0, 30)).Coverage);
        Assert.Equal(CoverageStatus.Partial, Summarize(cohort, Window(0, 121), Window(0, 90), Window(90, 120)).Coverage);
        _ = Assert.Throws<ArgumentException>("coverage", () => Summarize(cohort, Window(1, 120), Window(0, 90), Window(90, 120)));

        // A missing result leaves the total partial even when the other sessions fill the window.
        Assert.Equal(CoverageStatus.Partial,
            Summarize(SessionsFor(["child"], missing: true), Window(0, 90), Window(0, 90), null).Coverage);
        var none = Summarize(SessionsFor([]), Window(0, 90), Window(0, 90), null);
        Assert.Equal((CoverageStatus.Partial, 0m), (none.Coverage, none.Total.Amount));
    }

    [Fact]
    public void AReportedIntervalMustMatchItsCoverage()
    {
        var handle = Duration();
        var context = new ObservationContext("child", "a", Window(0, 90), "timer1", procedureKey: "timer");
        var batch = ObservationBatch.Create(handle.Variable, Shared.RecordStored(handle.Variable, context, 1m));
        var cohort = AssessmentCohort.Select(handle, batch, new("timer", ["child"], _ => true));
        DurationSummary Summarize(EffectiveTime covered)
        {
            return AssessmentSummary.TotalDuration(cohort, new DurationCoverage("session-v1", Window(0, 90), (_, _) => covered));
        }

        Assert.Equal(CoverageStatus.Complete, Summarize(Window(0, 90)).Coverage);
        _ = Assert.Throws<ArgumentException>("coverage", () => Summarize(Window(0, 80)));
        _ = Assert.Throws<ArgumentException>("exposure", () =>
            AssessmentSummary.Rate(1, new DecimalQuantity(1, KnownUnits.Kilogram)));
    }

    [Fact]
    public void AValidTotalStillNeedsValidationAgainstTheDestinationMeasure()
    {
        var coverage = new DurationCoverage("session-v1", Window(0, 120),
            (_, record) => record == "a" ? Window(0, 90) : Window(90, 120));
        var summary = AssessmentSummary.TotalDuration(SessionsFor(["child"]), coverage);
        var destination = new Measure<Amount>(new Uri("https://example.org/report"), MeasurementLevel.Ratio,
            "Reported duration", "How long?", unit: "min");
        var binding = MeasureBinding.Duration(destination, new DefinitionId("report", 1), "report", 1m);
        var handle = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding).Resolve<Amount, decimal>(destination.Id);
        Assert.False(AssessmentRecording.TryRecordQuantity(handle, summary.Total, TimeProvider.System, out var row, out var issue));
        Assert.Null(row);
        Assert.Equal("OutOfDomain", issue.Code);
    }
}

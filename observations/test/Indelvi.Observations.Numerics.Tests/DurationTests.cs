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
    private static readonly DateTimeOffset Start = DateTimeOffset.FromUnixTimeSeconds(1800000000);
    private static readonly AggregationRule Sessions = AggregationRule.DisjointDurations("session-v1");

    private static IMeasureBinding Binding(bool extensive = true)
    {
        var measure = new Measure<Amount>(new Uri("https://example.org/practice"),
            MeasurementLevel.Ratio, "Practice", "How long?", unit: "min", isExtensive: extensive);
        return MeasureBinding.Duration(measure, new DefinitionId("practice", 1), "timer", 240m);
    }

    internal static RegisteredMeasure<Amount, decimal> Duration()
    {
        var binding = Binding().WithAggregation(Sessions);
        return MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding).Resolve<Amount, decimal>(binding.Measure.Id);
    }

    private static EffectiveTime Window(int from, int to) => EffectiveTime.During(Start.AddSeconds(from), Start.AddSeconds(to));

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
    public void AggregationIsOptInCheckedAndPartOfTheVerifiedRegistration()
    {
        var plain = Binding();
        var declared = plain.WithAggregation(Sessions);
        Assert.Equal(AggregationRule.Descriptive, plain.Aggregation);
        Assert.Equal(Sessions, declared.Aggregation);
        var shapes = ObservationShapeRegistry.Default;
        var plainCatalogue = MeasureCatalogue.Create(shapes, plain);
        var extended = MeasureCatalogue.Create(shapes, declared, plain.WithAggregation(Sessions));
        Assert.Throws<ArgumentException>(() => MeasureCatalogue.Create(shapes, plain, declared));
        Assert.Throws<ArgumentException>(() => Binding(false).WithAggregation(Sessions));
        Assert.Throws<ArgumentException>(() => plain.WithAggregation(AggregationRule.DisjointTrials("trial")));
        var handle = plainCatalogue.Resolve<Amount, decimal>(plain.Measure.Id);
        var cohort = AssessmentCohort.Select(handle, ObservationBatch.Create(handle.Variable), new("timer", ["child"], _ => true));
        Assert.Throws<ArgumentException>(() => AssessmentSummary.TotalDuration(cohort,
            new DurationCoverage("session-v1", Window(0, 120), (_, _) => null)));

        using var mapping = new MemoryStream();
        BindingManifest.Create(extended, "archive", 1).Write(mapping);
        mapping.Position = 0;
        Assert.Throws<JsonException>(() => BindingManifest.Create(plainCatalogue, "archive", 1).Verify(mapping, 8192, 8));
        mapping.Position = 0;
        BindingManifest.Create(extended, "archive", 1).Verify(mapping, 8192, 8);
        mapping.Position = 0;
        var other = MeasureCatalogue.Create(shapes, plain.WithAggregation(AggregationRule.DisjointDurations("other")));
        Assert.Throws<JsonException>(() => BindingManifest.Create(other, "archive", 1).Verify(mapping, 8192, 8));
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
        Assert.Throws<ArgumentException>(() => AssessmentSummary.Rate(10, new DecimalQuantity(0, KnownUnits.Minute)));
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
        var binding = MeasureBinding.Duration(measure, new DefinitionId("hours", 1), "timer", 24m).WithAggregation(Sessions);
        var handle = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding).Resolve<Amount, decimal>(measure.Id);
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
        Assert.Throws<ArgumentException>("coverage", () => Total(0.3334m));
    }

    [Fact]
    public void GapYieldsASubtotalAndOverlapOrUnverifiedCoverageCannotBeSummed()
    {
        var cohort = SessionsFor(["child"]);
        DurationSummary Summarise(EffectiveTime? second) => AssessmentSummary.TotalDuration(cohort,
            new DurationCoverage("session-v1", Window(0, 150), (_, key) => key == "a" ? Window(0, 90) : second));
        Assert.Equal(CoverageStatus.Partial, Summarise(Window(120, 150)).Coverage);
        Assert.Throws<ArgumentException>(() => Summarise(Window(60, 120)));
        Assert.Throws<ArgumentException>(() => Summarise(Window(0, 90)));
        Assert.Throws<ArgumentException>(() => Summarise(Window(90, 100)));
        Assert.Throws<ArgumentException>(() => Summarise(Window(120, 180)));
        Assert.Throws<ArgumentException>(() => Summarise(null));
        Assert.Throws<ArgumentException>(() => Summarise(EffectiveTime.At(Start)));
        Assert.Throws<ArgumentException>(() => AssessmentSummary.TotalDuration(cohort,
            new DurationCoverage("some-other-rule", Window(0, 150), (_, _) => null)));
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
        var handle = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding).Resolve<Amount, decimal>(destination.Id);
        Assert.False(AssessmentRecording.TryRecordQuantity(handle, summary.Total, TimeProvider.System, out var row, out var issue));
        Assert.Null(row);
        Assert.Equal("OutOfDomain", issue.Code);
    }
}

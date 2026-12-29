// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.DataFrames;
using Axiotypic.DataFrames.Serialization;
using Axiotypic.Measurements;
using Axiotypic.Measurements.Numerics;
using Axiotypic.Observations;
using Axiotypic.Values.Units;
using Shared = Axiotypic.Observations.Observation;

namespace Indelvi.Observations.Numerics;

public sealed class CohortTests
{
    private readonly record struct Word(ulong Id) : IObservationParameter
    {
        public MeasurementParameterType ParameterType => MeasurementParameterType.Integer;
        public ulong GetIntegerId()
        {
            return Id;
        }

        public ReadOnlySpan<char> GetTextId()
        {
            return IObservationParameter.ThrowParameterMismatchException<char[]>();
        }
    }

    private static RegisteredMeasure<SpeechClarity, Word, byte> Clarity(string scheme = "word", string procedure = "speech",
        string path = "clarity", Func<ulong, Word>? decode = null)
    {
        var measure = new Measure<SpeechClarity, Word>(new Uri("https://example.org/" + path), MeasurementLevel.Ordinal,
            "Clarity", "How clear was the word?");
        var shapes = ObservationShapeRegistry.Default.WithShapes(
            [ObservationShape.Create<SpeechClarity, Word>(MeasureType.SpeechClarityWord)]);
        var binding = MeasureBinding.SpeechClarity(measure, new DefinitionId("clarity", 1), procedure,
            TargetCodec.Integer(scheme, decode ?? (id => new Word(id))));
        return MeasureCatalog.Create(shapes, binding).Resolve<SpeechClarity, Word, byte>(measure.Id);
    }

    private static ObservationContext Context(string id, string? target = "word:1", string procedure = "speech",
        string child = "child")
    {
        return new(child, id, sourceKey: "clinic", procedureKey: procedure, targetKey: target);
    }

    [Fact]
    public void ExclusionAtChecksBothEndsOfTheSource()
    {
        var handle = Clarity();
        var batch = ObservationBatch.Create(handle.Variable,
            Shared.RecordStored(handle.Variable, Context("a"), (byte)10),
            Shared.RecordStored(handle.Variable, Context("b", "word:2"), (byte)90));
        var cohort = AssessmentCohort.Select(handle, batch, new("speech", ["child"], _ => true, "word:1"));

        Assert.Null(cohort.ExclusionAt(0));
        Assert.Equal(AssessmentExclusion.OtherTarget, cohort.ExclusionAt(batch.Count - 1));
        _ = Assert.Throws<ArgumentOutOfRangeException>("sourceIndex", () => cohort.ExclusionAt(-1));
        _ = Assert.Throws<ArgumentOutOfRangeException>("sourceIndex", () => cohort.ExclusionAt(batch.Count));
    }

    [Fact]
    public void InvalidElementsIdentifyTheCollection()
    {
        _ = Assert.Throws<ArgumentException>("caseKeys", () => new AssessmentSelection("speech", [" "], _ => true));
        _ = Assert.Throws<ArgumentException>("caseKeys", () => new AssessmentSelection("speech", [null!], _ => true));
        _ = Assert.Throws<ArgumentException>("cohorts", () => AssessmentSummary.DistinctTargets<byte>([null!], _ => true));
    }

    [Fact]
    public void SelectionPrecedesMissingnessAndRetainsOrderedLevelsAndAttempts()
    {
        var handle = Clarity();
        var v = handle.Variable;
        var batch = ObservationBatch.Create(v,
            Shared.RecordStored(v, Context("a"), (byte)10),
            Shared.Missing(v, Context("b"), MissingReason.Declined),
            Shared.RecordStored(v, Context("c"), (byte)90),
            Shared.Missing(v, Context("d", "word:2"), MissingReason.Unknown));
        var selection = new AssessmentSelection("speech", ["child"], _ => true, "word:1");
        var cohort = AssessmentCohort.Select(handle, batch, selection);
        var projected = cohort.Project("clarity", MissingPolicy.Omit);
        Assert.Same(batch, projected.Cohort.Source);
        var column = projected.Column;
        Assert.Equal([0, 2], column.SourceIndices);
        Assert.Equal(1, column.MissingCount);
        Assert.Equal([1, 0, 1], column.CategoryCounts());
        Assert.True(column.TryQuantile(0.5, out var median));
        Assert.Equal(SpeechClarity.Unclear.GetCategory(), median);
        Assert.Equal(ExclusionReason.Missing, column.Exclusions[0].Reason);
        Assert.Equal(ExclusionReason.NotSelected, column.Exclusions[1].Reason);
        var rows = projected.Report.Rows;
        Assert.Equal([0, null, 1, null], rows.Select(r => r.OutputIndex));
        Assert.Equal(AssessmentExclusion.Missing, rows[1].Exclusion);
        Assert.Equal(MissingReason.Declined, rows[1].MissingReason);
        Assert.Equal(AssessmentExclusion.OtherTarget, rows[3].Exclusion);
        Assert.Equal(MissingReason.Unknown, rows[3].MissingReason);
        Assert.Same(batch[2].Context, rows[2].Context);
        Assert.Equal(1, Assert.Throws<ProjectionException>(() => cohort.Project("clarity", MissingPolicy.Reject)).SourceIndex);
        Assert.Equal(1, Assert.Throws<ProjectionException>(() => cohort.Project("clarity", MissingPolicy.Preserve)).SourceIndex);
        var empty = AssessmentCohort.Select(handle, batch, new("speech", [], _ => true, "word:1"));
        Assert.False(empty.Project("none", MissingPolicy.Reject).Column.TryQuantile(0.5, out _));
    }

    [Fact]
    public void TargetSelectionChecksTheRegisteredCodecProcedureAndRevision()
    {
        var handle = Clarity();
        var batch = ObservationBatch.Create(handle.Variable);
        _ = Assert.Throws<ArgumentException>(() => AssessmentCohort.Select(handle, batch, new("speech", [], _ => true)));
        _ = Assert.Throws<ArgumentException>("selection", () =>
            AssessmentCohort.Select(handle, batch, new("speech", [], _ => true, "word:01")));
        _ = Assert.Throws<ArgumentException>(() => AssessmentCohort.Select(handle, batch, new("other", [], _ => true, "word:1")));
        var other = Variable.Numeric(new DefinitionId("clarity", 2), MeasurementScale.Absolute, new NumericDomain<byte>(0, 99));
        _ = Assert.Throws<ArgumentException>(() => AssessmentCohort.Select(handle, ObservationBatch.Create(other),
            new("speech", [], _ => true, "word:1")));
    }

    [Fact]
    public void ATargetThatTheDecoderRejectsIsAnInvalidSelection()
    {
        Exception[] rejections = [new ArgumentOutOfRangeException(), new FormatException(), new OverflowException(),
            new ParameterTypeMismatchException()];
        foreach (var rejection in rejections)
        {
            var handle = Clarity(decode: _ => throw rejection);
            var error = Assert.Throws<ArgumentException>("selection", () => AssessmentCohort.Select(handle,
                ObservationBatch.Create(handle.Variable), new("speech", [], _ => true, "word:1")));
            Assert.Same(rejection, error.InnerException);
        }

        var broken = Clarity(decode: _ => throw new InvalidOperationException());
        _ = Assert.Throws<InvalidOperationException>(() => AssessmentCohort.Select(broken,
            ObservationBatch.Create(broken.Variable), new("speech", [], _ => true, "word:1")));
    }

    [Fact]
    public void AlignmentNeedsTheSameTarget()
    {
        var handle = Clarity();
        var v = handle.Variable;
        var batch = ObservationBatch.Create(v,
            Shared.RecordStored(v, Context("a"), (byte)90), Shared.RecordStored(v, Context("b", "word:2"), (byte)10));
        AssessmentCohort<byte> WordCohort(string word)
        {
            return AssessmentCohort.Select(handle, batch, new("speech", ["child"], _ => true, word));
        }

        var mapping = new AttemptMap("speech", "speech", (_, _) => "attempt", (_, _) => "attempt");
        _ = Assert.Single(AssessmentAlignment.Create(WordCohort("word:1"), WordCohort("word:1"), mapping).Rows);
        _ = Assert.Throws<ArgumentException>("mapping", () =>
            AssessmentAlignment.Create(WordCohort("word:1"), WordCohort("word:2"), mapping));
    }

    [Fact]
    public void DistinctWordsAreUnitedAcrossAttemptsAndSessions()
    {
        var handle = Clarity();
        var v = handle.Variable;
        var batch = ObservationBatch.Create(v,
            Shared.RecordStored(v, Context("a"), (byte)90),
            Shared.RecordStored(v, Context("b"), (byte)90),
            Shared.RecordStored(v, Context("c", "word:2"), (byte)90),
            Shared.RecordStored(v, Context("d", "word:3"), (byte)10),
            Shared.Missing(v, Context("e", "word:4"), MissingReason.Declined));
        AssessmentCohort<byte> WordCohort(string word)
        {
            return AssessmentCohort.Select(handle, batch, new("speech", ["child"], _ => true, word));
        }

        var first = WordCohort("word:1");
        var words = AssessmentSummary.DistinctTargets(
            [first, first, WordCohort("word:2"), WordCohort("word:3"), WordCohort("word:4")],
            value => value == SpeechClarity.Clear.GetCategory());
        Assert.True(words.SetEquals(["word:1", "word:2"]));
        var other = AssessmentCohort.Select(Clarity("other"), batch, new("speech", ["child"], _ => true, "other:1"));
        _ = Assert.Throws<ArgumentException>(() => AssessmentSummary.DistinctTargets([first, other], _ => true));
    }

    [Fact]
    public void DistinctTargetsNeedTheSameMeasureProcedurePopulationAndCases()
    {
        var handle = Clarity();
        var batch = ObservationBatch.Create(handle.Variable);
        static AssessmentSelection Selection(string[] cases, string procedure = "speech", string? population = null)
        {
            return new(procedure, cases, _ => true, "word:1", population);
        }

        var first = AssessmentCohort.Select(handle, batch, Selection(["child"]));
        Assert.Empty(AssessmentSummary.DistinctTargets([first, first], _ => true));
        AssessmentCohort<byte>[] others =
        [
            AssessmentCohort.Select(Clarity(path: "other"), batch, Selection(["child"])),
            AssessmentCohort.Select(Clarity(procedure: "other"), batch, Selection(["child"], "other")),
            AssessmentCohort.Select(handle, batch, Selection(["child"], population: "school-age")),
            AssessmentCohort.Select(handle, batch, Selection(["child", "other"])),
        ];
        Assert.All(others, other => Assert.Throws<ArgumentException>("cohorts", () =>
            AssessmentSummary.DistinctTargets([first, other], _ => true)));
    }

    [Fact]
    public void ACopyWithAnotherValueOrContextConflicts()
    {
        var handle = Clarity();
        var v = handle.Variable;
        var first = Shared.RecordStored(v, Context("a"), (byte)90);
        Axiotypic.Observations.Observation<byte>[] changes =
        [
            Shared.RecordStored(v, Context("a"), (byte)10),
            Shared.RecordStored(v, Context("a", "word:2"), (byte)90),
            Shared.Missing(v, Context("a"), MissingReason.Declined),
        ];
        Assert.All(changes, changed => Assert.Throws<ArgumentException>("batch", () =>
            AssessmentCohort.Select(handle, ObservationBatch.Create(v, first, changed), new("speech", ["child"], _ => true, "word:1"))));
        var copied = AssessmentCohort.Select(handle, ObservationBatch.Create(v, first, first), new("speech", ["child"], _ => true, "word:1"));
        Assert.Equal(AssessmentExclusion.Retransmission, copied.ExclusionAt(1));
    }

    [Fact]
    public void NeverAndPreservedMissingHaveDifferentValidityAndProtocolExclusionsAreIndependent()
    {
        var measure = new Measure<BehaviorFrequency>(new Uri("https://example.org/frequency"), MeasurementLevel.Ordinal,
            "Frequency", "How often?");
        var binding = MeasureBinding.BehaviorFrequency(measure, new DefinitionId("frequency", 1), "parent");
        var handle = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding).Resolve<BehaviorFrequency, byte>(measure.Id);
        var v = handle.Variable;
        var first = Shared.RecordStored(v, Context("a", null, "parent"), BehaviorFrequency.Never.GetCategory());
        var batch = ObservationBatch.Create(v, first,
            Shared.Missing(v, Context("b", null, "parent"), MissingReason.Declined),
            Shared.Missing(v, Context("c", null, "teacher"), MissingReason.Unknown),
            Shared.Missing(v, Context("d", null, "parent", "other"), MissingReason.Unknown),
            Shared.Missing(v, Context("e", null, "parent"), MissingReason.Unknown),
            Shared.RecordStored(v, first.Context, first.Value));
        var cases = new[] { "child" };
        var selection = new AssessmentSelection("parent", cases, c => c.RecordKey != "e");
        cases[0] = "other";
        var cohort = AssessmentCohort.Select(handle, batch, selection);
        var projected = cohort.Project("frequency", MissingPolicy.Preserve);
        Assert.Equal(new byte[] { 0, 0 }, projected.Column.Values);
        Assert.Equal([true, false], projected.Column.Present!);
        Assert.Equal(1, projected.Column.MissingCount);
        Assert.Equal(1, projected.Column.CategoryCounts().Sum());
        Assert.False(projected.Column.TryQuantile(0.5, out _));
        Assert.Null(projected.Report.Rows[1].Exclusion);
        Assert.Equal(MissingReason.Declined, projected.Report.Rows[1].MissingReason);
        Assert.Equal(AssessmentExclusion.OtherProcedure, cohort.ExclusionAt(2));
        Assert.Equal(AssessmentExclusion.OtherCase, cohort.ExclusionAt(3));
        Assert.Equal(AssessmentExclusion.Ineligible, cohort.ExclusionAt(4));
        Assert.Equal(AssessmentExclusion.Retransmission, cohort.ExclusionAt(5));
        var conflict = ObservationBatch.Create(v, first, Shared.Missing(v, first.Context, MissingReason.Declined));
        _ = Assert.Throws<ArgumentException>(() => AssessmentCohort.Select(handle, conflict, selection));
        _ = Assert.Throws<ArgumentException>(() => AssessmentCohort.Select(handle, batch, new("parent", cases, _ => true, "word:1")));
    }

    [Fact]
    public void ApproximationKeepsTheExactValuesUnitAndSourceMapOutsideFrameJson()
    {
        var handle = DurationTests.Duration();
        var v = handle.Variable;
        var batch = ObservationBatch.Create(v,
            Shared.RecordStored(v, Context("a", null, "timer"), 1m),
            Shared.Missing(v, Context("b", null, "timer"), MissingReason.Unknown),
            Shared.RecordStored(v, Context("c", null, "timer"), 1.0000000000000001m));
        var cohort = AssessmentCohort.Select(handle, batch, new("timer", ["child"], _ => true));
        var projected = cohort.ProjectDouble("practice", MissingPolicy.Omit);
        var exact = projected.Exact.Column;
        Assert.Equal(ProjectionPrecision.Approximate, projected.Column.Precision);
        Assert.Equal(ProjectionPrecision.Exact, exact.Precision);
        Assert.Equal(projected.Column.Values[0], projected.Column.Values[1]);
        Assert.NotEqual(exact.Values[0], exact.Values[1]);
        Assert.Equal([0, 2], exact.SourceIndices);
        Assert.Equal(exact.SourceIndices, projected.Column.SourceIndices);
        Assert.Same(KnownUnits.Minute, exact.SourceDefinition.StorageUnit);
        var frame = MeasuredFrame.Create(exact);
        var options = DataFrameJsonSharedOptions.SourceGenerated;
        var wire = JsonSerializer.Serialize(frame.Data, options);
        var restored = JsonSerializer.Deserialize<ReadOnlyDataFrame>(wire, options);
        var series = Assert.IsType<ReadOnlySeries<decimal>>(restored!["practice"]);
        Assert.Equal(1.0000000000000001m, series[1]);
        Assert.Equal("c", projected.Report.Rows[2].Context.RecordKey);
    }

    [Fact]
    public void AnExplicitPopulationAndTheRegisteredRepresentationAreRequiredEvenForEmptyData()
    {
        var measure = DurationTests.Duration().Measure;
        var id = new DefinitionId("duration", 1);
        var metadata = new VariableMetadata(PopulationKey: "school-age");
        var v = Variable.Quantity(id, MeasurementScale.Ratio, KnownUnits.Minute, new NumericDomain<decimal>(0, 60), metadata);
        var binding = MeasureBinding.Duration(measure, v, "timer");
        var handle = MeasureCatalog.Create(ObservationShapeRegistry.Default, binding).Resolve<Amount, decimal>(measure.Id);
        var batch = ObservationBatch.Create(v);
        var selected = new AssessmentSelection("timer", ["child"], _ => true, populationKey: "school-age");
        Assert.Empty(AssessmentCohort.Select(handle, batch, selected).Project("empty", MissingPolicy.Omit).Report.Rows);
        _ = Assert.Throws<ArgumentException>(() => AssessmentCohort.Select(handle, batch, new("timer", ["child"], _ => true)));
        var changed = Variable.Quantity(id, MeasurementScale.Ratio, KnownUnits.Second, new NumericDomain<decimal>(0, 60), metadata);
        _ = Assert.Throws<ArgumentException>(() => AssessmentCohort.Select(handle, ObservationBatch.Create(changed), selected));
    }
}

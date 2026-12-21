// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

public sealed class ObservationMigrationTests
{
    private static readonly ExchangeScope Scope = new("case", "archive");
    private static readonly DateTimeOffset Time = DateTimeOffset.FromUnixTimeMilliseconds(1733011200000);
    private static readonly Measure<Amount> Seconds = Duration("v1", "s");
    private static readonly Measure<Amount> Minutes = Duration("v2", "min");
    private static readonly Measure<SpeechClarity, TestParameter> Word = new(new Uri("https://example.org/word"),
        MeasurementLevel.Ordinal, "Word", "Word clarity");
    private static readonly ObservationShapeRegistry Shapes = ObservationShapeRegistry.Default.WithShapes(
        [ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.SpeechClarityWord)]);

    private static Measure<Amount> Duration(string name, string unit) => new(new Uri("https://example.org/" + name),
        MeasurementLevel.Ratio, "Practice", "Duration", unit: unit, isExtensive: true);

    private static BindingManifest Manifest() => BindingManifest.Create(MeasureCatalogue.Create(Shapes,
        MeasureBinding.Duration(Minutes, new DefinitionId("practice", 2), "timer", 240m),
        MeasureBinding.SpeechClarity(Word, new DefinitionId("clarity", 1), "prompted",
            TargetCodec.Integer("word-v1", id => new TestParameter(id)))), Scope.SourceKey, 2);

    private static Dictionary<MeasureId, MeasureId> Mappings() => new() { [Seconds.Id] = Minutes.Id };

    private static Observation<Amount> Row(long id, decimal seconds) => new(ObservationId.FromInt64(id),
        Time, Time.AddMinutes(1), Seconds.Id, new Amount(seconds));

    [Fact]
    public void CompactArchiveRequiresAnExplicitValueAndPreservesLegacyZero()
    {
        var options = ObservationShapeRegistry.Default.CreateJsonOptions(JsonContext.Default);
        var definition = JsonSerializer.Serialize<Measure>(Seconds, options);
        Assert.DoesNotContain("sequence", definition, StringComparison.Ordinal);
        var archived = Assert.IsType<Measure<Amount>>(JsonSerializer.Deserialize<Measure>(definition, options));
        var plan = ObservationMigration.Inspect(Manifest(), 1, [archived], Mappings());
        var prefix = $$"""{"d":2010,"i":1,"t":946684800000,"m":{{archived.Id}}""";

        MigrationPreview Preview(string json) => plan.DryRun([JsonSerializer.Deserialize<Observation>(json, options)!], _ => Scope);

        Assert.Throws<JsonException>(() => Preview(prefix + "}"));
        Assert.Throws<JsonException>(() => Preview(prefix + ",\"v\":90,\"v\":0}"));
        var row = Assert.Single(Preview(prefix + ",\"v\":0}").Rows);
        var converted = Assert.IsType<Observation<Amount>>(row.Candidate);
        Assert.Equal(Amount.Zero, converted.Value);
        Assert.Null(converted.Recorded);
        Assert.Equal(Observation.MinimumObservationTime, converted.Time);
        Assert.Equal(Minutes.Id, converted.MeasureId);
        Assert.Equal(ObservationId.FromInt64(1), converted.Id);
    }

    [Fact]
    public void PreviewKeepsSourceCoordinatesAndOnlyWritesAnExplicitlyAcceptedSubset()
    {
        var mappings = Mappings();
        var plan = ObservationMigration.Inspect(Manifest(), 1, [Seconds, Word, Seconds], mappings);
        mappings.Clear();
        Assert.Equal(1, plan.SourceCatalogueRevision);
        Assert.Equal(2, plan.Manifest.CatalogueRevision);
        Assert.Equal(1, plan.StatusCounts[MigrationStatus.Compatible]);
        Assert.Equal(1, plan.StatusCounts[MigrationStatus.Convertible]);
        Assert.Same(Minutes, plan.Inventory[0].Destination);

        var original = Row(1, 90);
        var word = new Observation<SpeechClarity, TestParameter>(ObservationId.FromInt64(5), Time, null,
            Word.Id, new TestParameter(17), SpeechClarity.Clear);
        var preview = plan.DryRun([original, Row(2, 1), Row(3, 14460), Row(4, 60), word, word, Row(6, 120)], _ => Scope);
        Assert.Equal(5, preview.AcceptedCount);
        Assert.Equal(2, preview.RejectedCount);
        Assert.Equal([0, 1, 2, 3, 4, 5, 6], preview.Rows.Select(r => r.SourceIndex));
        Assert.Equal(new int?[] { 0, null, null, 0, 1, 1, 2 }, preview.Rows.Select(r => r.BatchIndex));
        Assert.Equal(new int?[] { 0, null, null, 1, 0, 1, 0 }, preview.Rows.Select(r => r.RowIndex));
        Assert.Same(word, preview.Rows[4].Candidate);
        Assert.Same(original, preview.Rows[0].Original);
        Assert.Equal(90m, original.Value.GetAmount());
        Assert.Equal(Seconds.Id, original.MeasureId);
        Assert.Equal(ConversionError.Inexact, preview.Rows[1].Issue!.ConversionError);
        Assert.Equal(1, preview.IssueCounts["ConversionFailed"]);
        Assert.Equal(1, preview.IssueCounts["OutOfDomain"]);
        Assert.Null(preview.Rows[2].Candidate);

        using var data = new MemoryStream();
        using var metadata = new MemoryStream();
        Assert.Throws<InvalidOperationException>(() => preview.Write(data, metadata));
        Assert.Equal(0, data.Length);
        Assert.Equal(0, metadata.Length);
        preview.Write(data, metadata, allowPartial: true);
        metadata.Position = data.Position = 0;
        var report = ObservationExchange.ImportDataset(Manifest(), metadata, 8192, 8, data,
            new Shared.ObservationDatasetLimits(65536, 16, 2, 3, 3, 5), (_, _) => Scope);
        Assert.Equal(5, report.ImportedCount);
        Assert.Empty(report.IssueCounts);
        var first = Assert.IsType<Observation<Amount>>(report.Rows[0].Local);
        Assert.Equal(original.Id, first.Id);
        Assert.Equal(original.Time, first.Time);
        Assert.Equal(original.Recorded, first.Recorded);
        Assert.Equal(Minutes.Id, first.MeasureId);
        Assert.Equal(1.5m, first.Value.GetAmount());
        Assert.Equal(word, report.Rows[2].Local);
        Assert.Equal(word, report.Rows[3].Local);
        Assert.Equal(preview.Rows.Where(r => r.Candidate is not null).Select(r => r.Candidate),
            report.Rows.Select(r => r.Local));
    }

    [Fact]
    public void ConflictsRejectAllCopiesBeforeAssigningPositionsEvenForAPartialWrite()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [Seconds, Word], Mappings());
        var first = Row(1, 90);
        var later = new Observation<Amount>(first.Id, Time.AddSeconds(1), first.Recorded, Seconds.Id, first.Value);
        var word = new Observation<SpeechClarity, TestParameter>(first.Id, Time, null,
            Word.Id, new TestParameter(17), SpeechClarity.Clear);
        int calls = 0;
        var preview = plan.DryRun([first, Row(2, 30), Row(1, 90), word, later, Row(3, 60)], i =>
        {
            Assert.Equal(calls++, i);
            return Scope;
        });

        Assert.Equal(6, calls);
        Assert.Equal(4, preview.IssueCounts["RecordConflict"]);
        Assert.Equal(2, preview.AcceptedCount);
        Assert.Equal(new int?[] { null, 0, null, null, null, 0 }, preview.Rows.Select(r => r.BatchIndex));
        Assert.Equal(new int?[] { null, 0, null, null, null, 1 }, preview.Rows.Select(r => r.RowIndex));
        Assert.Same(first, preview.Rows[0].Original);
        Assert.All(preview.Rows.Where(r => r.Issue is not null), row => Assert.Null(row.Candidate));
        using var data = new MemoryStream();
        using var metadata = new MemoryStream();
        Assert.Throws<InvalidOperationException>(() => preview.Write(data, metadata));
        preview.Write(data, metadata, allowPartial: true);
        metadata.Position = data.Position = 0;
        var report = ObservationExchange.ImportDataset(Manifest(), metadata, 8192, 8, data,
            new Shared.ObservationDatasetLimits(65536, 16, 2, 3, 1, 2), (_, _) => Scope);
        Assert.Equal([ObservationId.FromInt64(2), ObservationId.FromInt64(3)], report.Rows.Select(r => r.Local!.Id));
    }

    [Fact]
    public void AConflictingTimeOrCaseBlocksTheIdentifierButAnUntrustedCopyDoesNot()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [Seconds], Mappings());
        var first = Row(1, 90);
        var later = new Observation<Amount>(first.Id, Time.AddSeconds(1), first.Recorded, Seconds.Id, first.Value);
        var otherCase = new ExchangeScope("other", Scope.SourceKey);
        var preview = plan.DryRun([first, later, Row(2, 30), Row(2, 30), Row(3, 60), Row(3, 90)],
            i => i switch { 3 => otherCase, 5 => null, _ => Scope });
        Assert.Equal(4, preview.IssueCounts["RecordConflict"]);
        Assert.Equal("UnknownScope", preview.Rows[5].Issue!.Code);
        Assert.Equal(4, Assert.Single(preview.Rows, row => row.Candidate is not null).SourceIndex);
    }

    [Fact]
    public void MixedHistoricalUnitsBlockTheWholeIdentifierEvenWithAnExplicitMapping()
    {
        var reused = Duration("v1", "min");
        Assert.Equal(Seconds.Id, reused.Id);
        var plan = ObservationMigration.Inspect(Manifest(), 1, [Seconds, reused, Seconds], Mappings());
        Assert.Equal(MigrationStatus.Conflicting, Assert.Single(plan.Inventory).Status);
        var preview = plan.DryRun([Row(1, 1), Row(2, 60)], _ => Scope);
        Assert.Equal(2, preview.IssueCounts["DefinitionConflict"]);
        Assert.Empty(preview.Dataset.Batches);
        Assert.All(preview.Rows, r => Assert.Null(r.Candidate));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown")]
    public void NoUnitEvidenceMeansNoConversion(string? unit)
    {
        var original = new Measure<Amount>(Seconds.Id, Seconds.Uri, MeasurementLevel.Ratio,
            "Practice", "Duration", 0, unit, isExtensive: true);
        var plan = ObservationMigration.Inspect(Manifest(), 1, [original], Mappings());
        Assert.Equal(MigrationStatus.Unresolved, Assert.Single(plan.Inventory).Status);
        Assert.Equal("UnresolvedMeasure", plan.DryRun([Row(1, 90)], _ => Scope).Rows[0].Issue!.Code);
    }

    [Fact]
    public void RemappingNeedsAnExplicitDestinationWithANewIdentity()
    {
        var archived = Duration("v2", "s");
        var plan = ObservationMigration.Inspect(Manifest(), 1, [Seconds, archived]);
        Assert.Equal(MigrationStatus.Unresolved, plan.Inventory[0].Status);
        Assert.Equal(MigrationStatus.Conflicting, plan.Inventory[1].Status);
        var identity = new Dictionary<MeasureId, MeasureId> { [archived.Id] = Minutes.Id };
        var mapped = ObservationMigration.Inspect(Manifest(), 1, [archived], identity);
        Assert.Equal(MigrationStatus.Conflicting, Assert.Single(mapped.Inventory).Status);
        Assert.Throws<ArgumentOutOfRangeException>(() => ObservationMigration.Inspect(Manifest(), 0, [Seconds]));
    }

    [Fact]
    public void RejectsUnresolvedOrUntrustedScopesAndWrongShapesAtTheirOriginalPositions()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [Seconds], Mappings());
        var wrong = new Observation<SpeechClarity>(ObservationId.FromInt64(3), Time, null, Seconds.Id, SpeechClarity.Clear);
        var preview = plan.DryRun([Row(1, 30), Row(2, 30), wrong, Minutes.CreateObservation(new Amount(10m))],
            i => i switch { 0 => null, 1 => new ExchangeScope(Scope.CaseKey, "other"), _ => Scope });
        Assert.Equal(["UnknownScope", "ScopeMismatch", "ShapeMismatch", "UnresolvedMeasure"],
            preview.Rows.Select(r => r.Issue!.Code));
        Assert.Equal(0, preview.AcceptedCount);
    }

    [Fact]
    public void RefusesExistingOrSharedDestinationsBeforeWritingEitherFile()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [Seconds], Mappings());
        var preview = plan.DryRun([Row(1, 90)], _ => Scope);
        using var empty = new MemoryStream();
        using var archive = new MemoryStream("original"u8.ToArray());
        Assert.Throws<ArgumentException>(() => preview.Write(empty, empty));
        Assert.Throws<ArgumentException>(() => preview.Write(empty, archive));
        Assert.Throws<ArgumentException>(() => preview.Write(archive, empty));
        Assert.Equal(0, empty.Length);
        Assert.Equal("original"u8.ToArray(), archive.ToArray());
    }

    [Fact]
    public void ExplicitMappingCannotOverrideAUriConflictOrAnAmbiguousRoute()
    {
        var changed = new Measure<Amount>(Seconds.Id, new Uri("https://example.org/other"), MeasurementLevel.Ratio,
            "Practice", "Duration", 0, "s", isExtensive: true);
        var conflict = ObservationMigration.Inspect(Manifest(), 1, [changed], Mappings());
        Assert.Equal(MigrationStatus.Conflicting, Assert.Single(conflict.Inventory).Status);

        var other = Duration("other-minutes", "min");
        var id = new DefinitionId("practice", 2);
        var ambiguous = MeasureCatalogue.Create(Shapes,
            MeasureBinding.Duration(Minutes, id, "timer", 240m),
            MeasureBinding.Duration(other, id, "timer", 240m));
        var manifest = BindingManifest.Create(ambiguous, Scope.SourceKey, 2);
        var plan = ObservationMigration.Inspect(manifest, 1, [Seconds, Minutes], Mappings());
        Assert.Equal(2, plan.StatusCounts[MigrationStatus.Conflicting]);
        Assert.Equal(1, plan.DryRun([Row(1, 90)], _ => Scope).RejectedCount);
    }
}

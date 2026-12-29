// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

public sealed class ObservationMigrationTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;
    private static readonly ExchangeScope s_scope = new("case", "archive");
    private static readonly DateTimeOffset s_time = DateTimeOffset.FromUnixTimeMilliseconds(1733011200000);
    private static readonly Measure<Amount> s_seconds = Duration("v1", "s");
    private static readonly Measure<Amount> s_minutes = Duration("v2", "min");
    private static readonly Measure<SpeechClarity, TestParameter> s_word = new(new Uri("https://example.org/word"),
        MeasurementLevel.Ordinal, "Word", "Word clarity");
    private static readonly ObservationShapeRegistry s_shapes = ObservationShapeRegistry.Default.WithShapes(
        [ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.SpeechClarityWord)]);

    private static Measure<Amount> Duration(string name, string unit)
    {
        return new(new Uri("https://example.org/" + name),
        MeasurementLevel.Ratio, "Practice", "Duration", unit: unit, isExtensive: true);
    }

    private static BindingManifest Manifest()
    {
        return BindingManifest.Create(MeasureCatalog.Create(s_shapes,
        MeasureBinding.Duration(s_minutes, new DefinitionId("practice", 2), "timer", 240m),
        MeasureBinding.SpeechClarity(s_word, new DefinitionId("clarity", 1), "prompted",
            TargetCodec.Integer("word-v1", id => new TestParameter(id)))), s_scope.SourceKey, 2);
    }

    private static Dictionary<MeasureId, MeasureId> Mappings()
    {
        return new() { [s_seconds.Id] = s_minutes.Id };
    }

    private static Observation<Amount> Row(long id, decimal seconds)
    {
        return new(ObservationId.FromInt64(id),
        s_time, s_time.AddMinutes(1), s_seconds.Id, new Amount(seconds));
    }

    [Fact]
    public void NullElementsIdentifyTheArchiveCollection()
    {
        var manifest = Manifest();
        _ = Assert.Throws<ArgumentException>("definitions", () => ObservationMigration.Inspect(manifest, 1, [null!]));

        var plan = ObservationMigration.Inspect(manifest, 1, [s_seconds]);
        _ = Assert.Throws<ArgumentException>("rows", () => plan.DryRun([null!], _ => s_scope));
    }

    [Fact]
    public void CompactArchiveRequiresAnExplicitValueAndPreservesLegacyZero()
    {
        var options = ObservationShapeRegistry.Default.CreateJsonOptions(JsonContext.Default);
        var definition = JsonSerializer.Serialize<Measure>(s_seconds, options);
        Assert.DoesNotContain("sequence", definition, StringComparison.Ordinal);
        var archived = Assert.IsType<Measure<Amount>>(JsonSerializer.Deserialize<Measure>(definition, options));
        var plan = ObservationMigration.Inspect(Manifest(), 1, [archived], Mappings());
        var prefix = $$"""{"d":2010,"i":1,"t":946684800000,"m":{{archived.Id}}""";

        MigrationPreview Preview(string json)
        {
            return plan.DryRun([JsonSerializer.Deserialize<Observation>(json, options)!], _ => s_scope);
        }

        _ = Assert.Throws<JsonException>(() => Preview(prefix + "}"));
        _ = Assert.Throws<JsonException>(() => Preview(prefix + ",\"v\":90,\"v\":0}"));
        var row = Assert.Single(Preview(prefix + ",\"v\":0}").Rows);
        var converted = Assert.IsType<Observation<Amount>>(row.Candidate);
        Assert.Equal(Amount.Zero, converted.Value);
        Assert.Null(converted.Recorded);
        Assert.Equal(Observation.MinimumObservationTime, converted.Time);
        Assert.Equal(s_minutes.Id, converted.MeasureId);
        Assert.Equal(ObservationId.FromInt64(1), converted.Id);
    }

    [Fact]
    public async Task PreviewKeepsSourceCoordinatesAndOnlyWritesAnExplicitlyAcceptedSubset()
    {
        var mappings = Mappings();
        var plan = ObservationMigration.Inspect(Manifest(), 1, [s_seconds, s_word, s_seconds], mappings);
        mappings.Clear();
        Assert.Equal(1, plan.SourceCatalogRevision);
        Assert.Equal(2, plan.Manifest.CatalogRevision);
        Assert.Equal(1, plan.StatusCounts[MigrationStatus.Compatible]);
        Assert.Equal(1, plan.StatusCounts[MigrationStatus.Convertible]);
        Assert.Same(s_minutes, plan.Inventory[0].Destination);

        var original = Row(1, 90);
        var word = new Observation<SpeechClarity, TestParameter>(ObservationId.FromInt64(5), s_time, null,
            s_word.Id, new TestParameter(17), SpeechClarity.Clear);
        var preview = plan.DryRun([original, Row(2, 1), Row(3, 14460), Row(4, 60), word, word, Row(6, 120)], _ => s_scope);
        Assert.Equal(5, preview.AcceptedCount);
        Assert.Equal(2, preview.RejectedCount);
        Assert.Equal([0, 1, 2, 3, 4, 5, 6], preview.Rows.Select(r => r.SourceIndex));
        Assert.Equal([0, null, null, 0, 1, 1, 2], preview.Rows.Select(r => r.BatchIndex));
        Assert.Equal([0, null, null, 1, 0, 1, 0], preview.Rows.Select(r => r.RowIndex));
        Assert.Same(word, preview.Rows[4].Candidate);
        var accepted = preview.Rows[0];
        Assert.True(accepted.IsAccepted);
        Assert.Same(original, accepted.Original);
        Assert.Equal(s_minutes.Id, accepted.Candidate.MeasureId);
        Assert.Equal((0, 0), (accepted.BatchIndex.Value, accepted.RowIndex.Value));
        Assert.Null(accepted.Issue);
        Assert.Equal(90m, original.Value.GetAmount());
        Assert.Equal(s_seconds.Id, original.MeasureId);
        var rejected = preview.Rows[1];
        Assert.False(rejected.IsAccepted);
        Assert.Equal(ConversionError.Inexact, rejected.Issue.ConversionError);
        Assert.Null(rejected.Candidate);
        Assert.Equal(1, preview.IssueCounts[AssessmentIssueCodes.ConversionFailed]);
        Assert.Equal(1, preview.IssueCounts["OutOfDomain"]);
        Assert.Null(preview.Rows[2].Candidate);

        using var data = new MemoryStream();
        using var metadata = new MemoryStream();
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => preview.WriteAsync(data, metadata, cancellationToken: Cancellation));
        Assert.Equal(0, data.Length);
        Assert.Equal(0, metadata.Length);
        await preview.WriteAsync(data, metadata, allowPartial: true, Cancellation);
        metadata.Position = data.Position = 0;
        var report = await ObservationExchange.ImportDatasetAsync(Manifest(), metadata, 8192, 8, data,
            new Shared.ObservationDatasetLimits(65536, 16, 2, 3, 3, 5), (_, _) => s_scope, Cancellation);
        Assert.Equal(5, report.ImportedCount);
        Assert.Empty(report.IssueCounts);
        var first = Assert.IsType<Observation<Amount>>(report.Rows[0].Local);
        Assert.Equal(original.Id, first.Id);
        Assert.Equal(original.Time, first.Time);
        Assert.Equal(original.Recorded, first.Recorded);
        Assert.Equal(s_minutes.Id, first.MeasureId);
        Assert.Equal(1.5m, first.Value.GetAmount());
        Assert.Equal(word, report.Rows[2].Local);
        Assert.Equal(word, report.Rows[3].Local);
        Assert.Equal(preview.Rows.Where(r => r.Candidate is not null).Select(r => r.Candidate),
            report.Rows.Select(r => r.Local));
    }

    [Fact]
    public async Task ConflictsRejectAllCopiesBeforeAssigningPositionsEvenForAPartialWrite()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [s_seconds, s_word], Mappings());
        var first = Row(1, 90);
        var later = new Observation<Amount>(first.Id, s_time.AddSeconds(1), first.Recorded, s_seconds.Id, first.Value);
        var word = new Observation<SpeechClarity, TestParameter>(first.Id, s_time, null,
            s_word.Id, new TestParameter(17), SpeechClarity.Clear);
        var calls = 0;
        var preview = plan.DryRun([first, Row(2, 30), Row(1, 90), word, later, Row(3, 60)], i =>
        {
            Assert.Equal(calls++, i);
            return s_scope;
        });

        Assert.Equal(6, calls);
        Assert.Equal(4, preview.IssueCounts[AssessmentIssueCodes.RecordConflict]);
        Assert.Equal(2, preview.AcceptedCount);
        Assert.Equal([null, 0, null, null, null, 0], preview.Rows.Select(r => r.BatchIndex));
        Assert.Equal([null, 0, null, null, null, 1], preview.Rows.Select(r => r.RowIndex));
        Assert.Same(first, preview.Rows[0].Original);
        Assert.All(preview.Rows.Where(r => r.Issue is not null), row => Assert.Null(row.Candidate));
        using var data = new MemoryStream();
        using var metadata = new MemoryStream();
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => preview.WriteAsync(data, metadata, cancellationToken: Cancellation));
        await preview.WriteAsync(data, metadata, allowPartial: true, Cancellation);
        metadata.Position = data.Position = 0;
        var report = await ObservationExchange.ImportDatasetAsync(Manifest(), metadata, 8192, 8, data,
            new Shared.ObservationDatasetLimits(65536, 16, 2, 3, 1, 2), (_, _) => s_scope, Cancellation);
        Assert.Equal([ObservationId.FromInt64(2), ObservationId.FromInt64(3)], report.Rows.Select(r => r.Local!.Id));
    }

    // JSON cannot hold half of a surrogate pair. The dry run must find it, because the write would name no row.
    [Fact]
    public async Task TextThatJsonCannotHoldIsRejectedBeforeTheWrite()
    {
        var item = new Measure<Completeness, TextParameter>(new Uri("https://example.org/item"), MeasurementLevel.Ordinal,
            "Item", "Item completion");
        var shapes = s_shapes.WithShapes([ObservationShape.Create<Completeness, TextParameter>(MeasureType.CompletenessWord)]);
        var manifest = BindingManifest.Create(MeasureCatalog.Create(shapes, MeasureBinding.Completeness(item,
            new DefinitionId("complete", 1), "single", TargetCodec.Text("item-v1", id => new TextParameter(id)))), s_scope.SourceKey, 1);
        Observation Answer(long id, string text)
        {
            return new Observation<Completeness, TextParameter>(ObservationId.FromInt64(id), s_time, null, item.Id,
                new TextParameter(text), Completeness.Complete);
        }

        var preview = ObservationMigration.Inspect(manifest, 1, [item])
            .DryRun([Answer(1, "a\uD800"), Answer(2, "a\U0001F600")], _ => s_scope);
        Assert.Equal(AssessmentIssueCodes.InvalidTarget, preview.Rows[0].Issue!.Code);
        Assert.Equal(1, preview.AcceptedCount);
        using var data = new MemoryStream();
        using var metadata = new MemoryStream();
        await preview.WriteAsync(data, metadata, allowPartial: true, Cancellation);
        Assert.NotEqual(0, data.Length);

        _ = Assert.Throws<ArgumentException>("caseKey", () => new ExchangeScope("child\uD800", "clinic"));
        _ = Assert.Throws<ArgumentException>("sourceKey", () => new ExchangeScope("child", "\uDC00clinic"));
    }

    [Fact]
    public void AConflictingTimeOrCaseBlocksTheIdentifierButAnUntrustedCopyDoesNot()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [s_seconds], Mappings());
        var first = Row(1, 90);
        var later = new Observation<Amount>(first.Id, s_time.AddSeconds(1), first.Recorded, s_seconds.Id, first.Value);
        var otherCase = new ExchangeScope("other", s_scope.SourceKey);
        var otherSource = new ExchangeScope(s_scope.CaseKey, "elsewhere");
        var preview = plan.DryRun(
            [first, later, Row(2, 30), Row(2, 30), Row(3, 60), Row(3, 90), Row(4, 60), Row(4, 90)],
            i => i switch { 3 => otherCase, 5 => null, 7 => otherSource, _ => s_scope });
        Assert.Equal(4, preview.IssueCounts[AssessmentIssueCodes.RecordConflict]);
        Assert.Equal(AssessmentIssueCodes.UnknownScope, preview.Rows[5].Issue!.Code);
        Assert.Equal(AssessmentIssueCodes.ScopeMismatch, preview.Rows[7].Issue!.Code);
        Assert.Equal([4, 6], preview.Rows.Where(row => row.Candidate is not null).Select(row => row.SourceIndex));
    }

    [Fact]
    public void MixedHistoricalUnitsBlockTheWholeIdentifierEvenWithAnExplicitMapping()
    {
        var reused = Duration("v1", "min");
        Assert.Equal(s_seconds.Id, reused.Id);
        var plan = ObservationMigration.Inspect(Manifest(), 1, [s_seconds, reused, s_seconds], Mappings());
        var entry = Assert.Single(plan.Inventory);
        Assert.Equal(MigrationStatus.Conflicting, entry.Status);
        Assert.Same(s_minutes, entry.Destination);
        var preview = plan.DryRun([Row(1, 1), Row(2, 60)], _ => s_scope);
        Assert.Equal(2, preview.IssueCounts[AssessmentIssueCodes.DefinitionConflict]);
        Assert.Empty(preview.Dataset.Batches);
        Assert.All(preview.Rows, r => Assert.Null(r.Candidate));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown")]
    public void NoUnitEvidenceMeansNoConversion(string? unit)
    {
        var original = Measure<Amount>.FromStoredDefinition(s_seconds.Id, s_seconds.Uri, MeasurementLevel.Ratio,
            "Practice", "Duration", 0, unit, isExtensive: true);
        var plan = ObservationMigration.Inspect(Manifest(), 1, [original], Mappings());
        Assert.Equal(MigrationStatus.Unresolved, Assert.Single(plan.Inventory).Status);
        Assert.Equal(AssessmentIssueCodes.UnresolvedMeasure, plan.DryRun([Row(1, 90)], _ => s_scope).Rows[0].Issue!.Code);
    }

    [Fact]
    public void RemappingNeedsAnExplicitDestinationWithANewIdentity()
    {
        var archived = Duration("v2", "s");
        var plan = ObservationMigration.Inspect(Manifest(), 1, [s_seconds, archived]);
        Assert.Equal(MigrationStatus.Unresolved, plan.Inventory[0].Status);
        Assert.Equal(MigrationStatus.Conflicting, plan.Inventory[1].Status);
        var identity = new Dictionary<MeasureId, MeasureId> { [archived.Id] = s_minutes.Id };
        var mapped = ObservationMigration.Inspect(Manifest(), 1, [archived], identity);
        Assert.Equal(MigrationStatus.Conflicting, Assert.Single(mapped.Inventory).Status);
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => ObservationMigration.Inspect(Manifest(), 0, [s_seconds]));
    }

    [Fact]
    public void AMappedDurationMustKeepItsLevelAndWhetherItAdds()
    {
        static Measure<Amount> Practice(Uri uri, string unit, MeasurementLevel level, bool isExtensive = false)
        {
            return new(uri, level, "Practice", "Duration", unit: unit, isExtensive: isExtensive);
        }

        var destination = Practice(s_minutes.Uri, "min", MeasurementLevel.Ratio);
        var manifest = BindingManifest.Create(MeasureCatalog.Create(s_shapes,
            MeasureBinding.Duration(destination, new DefinitionId("practice", 2), "timer", 240m)), s_scope.SourceKey, 2);
        MigrationStatus Status(MeasurementLevel level, bool isExtensive = false)
        {
            var original = Practice(s_seconds.Uri, "s", level, isExtensive);
            return Assert.Single(ObservationMigration.Inspect(manifest, 1, [original], Mappings()).Inventory).Status;
        }

        Assert.Equal(MigrationStatus.Convertible, Status(MeasurementLevel.Ratio));
        Assert.Equal(MigrationStatus.Conflicting, Status(MeasurementLevel.Ratio, isExtensive: true));
        Assert.Equal(MigrationStatus.Conflicting, Status(MeasurementLevel.Interval));
    }

    [Fact]
    public void RejectsUnresolvedOrUntrustedScopesAndWrongShapesAtTheirOriginalPositions()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [s_seconds], Mappings());
        var wrong = new Observation<SpeechClarity>(ObservationId.FromInt64(3), s_time, null, s_seconds.Id, SpeechClarity.Clear);
        var preview = plan.DryRun([Row(1, 30), Row(2, 30), wrong, s_minutes.CreateObservation(new Amount(10m))],
            i => i switch { 0 => null, 1 => new ExchangeScope(s_scope.CaseKey, "other"), _ => s_scope });
        Assert.Equal([AssessmentIssueCodes.UnknownScope, AssessmentIssueCodes.ScopeMismatch, AssessmentIssueCodes.ShapeMismatch, AssessmentIssueCodes.UnresolvedMeasure],
            preview.Rows.Select(r => r.Issue!.Code));
        Assert.Equal(0, preview.AcceptedCount);
    }

    [Fact]
    public async Task RefusesExistingOrSharedDestinationsBeforeWritingEitherFile()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [s_seconds], Mappings());
        var preview = plan.DryRun([Row(1, 90)], _ => s_scope);
        using var empty = new MemoryStream();
        using var archive = new MemoryStream("original"u8.ToArray());
        _ = await Assert.ThrowsAsync<ArgumentException>(() => preview.WriteAsync(empty, empty, cancellationToken: Cancellation));
        _ = await Assert.ThrowsAsync<ArgumentException>(() => preview.WriteAsync(empty, archive, cancellationToken: Cancellation));
        _ = await Assert.ThrowsAsync<ArgumentException>(() => preview.WriteAsync(archive, empty, cancellationToken: Cancellation));
        using var readOnly = new MemoryStream([], writable: false);
        _ = await Assert.ThrowsAsync<ArgumentException>(() => preview.WriteAsync(empty, readOnly, cancellationToken: Cancellation));
        _ = await Assert.ThrowsAsync<ArgumentException>(() => preview.WriteAsync(readOnly, empty, cancellationToken: Cancellation));
        Assert.Equal(0, empty.Length);
        Assert.Equal("original"u8.ToArray(), archive.ToArray());
    }

    // A web server's request and response bodies refuse synchronous reads and writes.
    [Fact]
    public async Task FilesAreWrittenAndReadWithoutBlockingOnAStream()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [s_seconds], Mappings());
        var preview = plan.DryRun([Row(1, 90)], _ => s_scope);
        using var data = new AsyncOnlyStream();
        using var metadata = new AsyncOnlyStream();
        await preview.WriteAsync(data, metadata, cancellationToken: Cancellation);
        data.Position = metadata.Position = 0;
        var report = await ObservationExchange.ImportDatasetAsync(Manifest(), metadata, 8192, 8, data,
            new Shared.ObservationDatasetLimits(65536, 16, 2, 3, 1, 1), (_, _) => s_scope, Cancellation);
        Assert.Equal(1, report.ImportedCount);
    }

    [Fact]
    public async Task CancelingStopsBeforeEitherFileIsWrittenOrAnyScopeIsLookedUp()
    {
        var plan = ObservationMigration.Inspect(Manifest(), 1, [s_seconds], Mappings());
        var preview = plan.DryRun([Row(1, 90)], _ => s_scope);
        using var data = new MemoryStream();
        using var metadata = new MemoryStream();
        var canceled = new CancellationToken(canceled: true);
        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => preview.WriteAsync(data, metadata, cancellationToken: canceled));
        Assert.Equal(0, data.Length + metadata.Length);

        await preview.WriteAsync(data, metadata, cancellationToken: Cancellation);
        data.Position = metadata.Position = 0;
        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ObservationExchange.ImportDatasetAsync(
            Manifest(), metadata, 8192, 8, data, new Shared.ObservationDatasetLimits(65536, 16, 2, 3, 1, 1),
            (_, _) => throw new InvalidOperationException("The import was canceled."), canceled));
    }

    [Fact]
    public void ExplicitMappingCannotOverrideAUriConflictOrAnAmbiguousRoute()
    {
        var changed = Measure<Amount>.FromStoredDefinition(s_seconds.Id, new Uri("https://example.org/other"), MeasurementLevel.Ratio,
            "Practice", "Duration", 0, "s", isExtensive: true);
        var conflict = ObservationMigration.Inspect(Manifest(), 1, [changed], Mappings());
        Assert.Equal(MigrationStatus.Conflicting, Assert.Single(conflict.Inventory).Status);

        var other = Duration("other-minutes", "min");
        var id = new DefinitionId("practice", 2);
        var ambiguous = MeasureCatalog.Create(s_shapes,
            MeasureBinding.Duration(s_minutes, id, "timer", 240m),
            MeasureBinding.Duration(other, id, "timer", 240m));
        var manifest = BindingManifest.Create(ambiguous, s_scope.SourceKey, 2);
        var plan = ObservationMigration.Inspect(manifest, 1, [s_seconds, s_minutes], Mappings());
        Assert.Equal(2, plan.StatusCounts[MigrationStatus.Conflicting]);
        Assert.Equal(1, plan.DryRun([Row(1, 90)], _ => s_scope).RejectedCount);
    }
}

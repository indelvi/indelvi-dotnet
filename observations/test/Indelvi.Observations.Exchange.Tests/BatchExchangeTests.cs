// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using System.Text.Json;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

public sealed class BatchExchangeTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;
    private static readonly ExchangeScope s_expected = new("child", "clinic");
    private static readonly DateTimeOffset s_time = DateTimeOffset.FromUnixTimeMilliseconds(1733011200000);
    private static readonly DefinitionId s_rating = new("clarity", 1);
    private static readonly Measure<SpeechClarity> s_independent = Clarity("independent");
    private static readonly Measure<SpeechClarity> s_prompted = Clarity("prompted");
    private static readonly Measure<SpeechClarity, TestParameter> s_word = new(new Uri("https://example.org/word"),
        MeasurementLevel.Ordinal, "Clarity", "Word clarity");
    private static readonly ObservationShapeRegistry s_shapes = ObservationShapeRegistry.Default.WithShapes(
        [ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.SpeechClarityWord)]);

    private static Measure<SpeechClarity> Clarity(string suffix)
    {
        return new(new Uri("https://example.org/" + suffix),
        MeasurementLevel.Ordinal, "Clarity", "Clear?");
    }

    private static MeasureCatalog Catalog()
    {
        return MeasureCatalog.Create(s_shapes,
        MeasureBinding.SpeechClarity(s_independent, s_rating, "independent"),
        MeasureBinding.SpeechClarity(s_prompted, s_rating, "prompted"),
        MeasureBinding.SpeechClarity(s_word, s_rating, "independent", TargetCodec.Integer("word-v1", id => new TestParameter(id))));
    }

    private static Shared.ObservationContext Context(string key, string procedure = "independent", string? target = null)
    {
        return new(s_expected.CaseKey, key, Shared.EffectiveTime.At(s_time), s_expected.SourceKey, target, procedure);
    }

    [Fact]
    public void StandaloneBatchPreservesPositionsAndIndependentScopes()
    {
        var catalog = Catalog();
        var handle = catalog.Resolve<SpeechClarity, byte>(s_independent.Id);
        var local = new Observation<SpeechClarity>(ObservationId.FromInt64(1), s_time, null, s_independent.Id, SpeechClarity.Clear);
        var exported = ObservationExchange.ExportBatch(handle, [local, local], _ => s_expected);
        Assert.Equal(2, exported.Count);
        var variable = handle.Variable;
        var source = Shared.ObservationBatch.Create(variable,
            exported[0], Shared.Observation.Missing(variable, Context("2"), Shared.MissingReason.Declined),
            exported[1], Shared.Observation.RecordStored(variable, Context("3", "prompted"), (byte)50),
            Shared.Observation.RecordStored(variable, Context("4"), (byte)10));

        using var stream = new MemoryStream();
        Shared.ObservationJson.WriteBatch(stream, source);
        stream.Position = 0;
        var restored = Shared.ObservationJson.ReadBatch<byte>(stream, catalog.Variables,
            new Shared.ObservationJsonLimits((int)stream.Length, 12, 5));
        var report = ObservationExchange.ImportBatch(handle, restored, i => i == 2 ? null : s_expected);
        Assert.Same(restored, report.Source);
        Assert.Equal(2, report.ImportedCount);
        Assert.Equal(3, report.RejectedCount);
        Assert.Equal(1, report.IssueCounts[AssessmentIssueCodes.MissingResult]);
        Assert.Equal([0, 1, 2, 3, 4], report.Rows.Select(r => r.RowIndex));
        var accepted = report.Rows[0];
        Assert.True(accepted.IsAccepted);
        Assert.Equal(local, accepted.Imported.Local);
        var rejected = report.Rows[1];
        Assert.False(rejected.IsAccepted);
        Assert.Equal(AssessmentIssueCodes.MissingResult, rejected.Issue.Code);
        Assert.Equal(Shared.MissingReason.Declined, report.Source[1].Reason);
        Assert.Equal(AssessmentIssueCodes.UnknownScope, report.Rows[2].Issue!.Code);
        Assert.Equal(AssessmentIssueCodes.ProcedureMismatch, report.Rows[3].Issue!.Code);
        Assert.Equal(SpeechClarity.Unclear, report.Rows[4].Imported!.Local.Value);
        Assert.All(report.Rows, r => Assert.NotEqual(r.Issue is null, r.Imported is null));
    }

    [Fact]
    public void ExportRejectsConflictsButKeepsRetransmissionsAndSeparateSourceNamespaces()
    {
        var handle = Catalog().Resolve<SpeechClarity, byte>(s_independent.Id);
        var first = new Observation<SpeechClarity>(ObservationId.FromInt64(1), s_time, null, s_independent.Id, SpeechClarity.Clear);
        var later = new Observation<SpeechClarity>(first.Id, s_time.AddSeconds(1), null, s_independent.Id, first.Value);
        var otherSource = new ExchangeScope(s_expected.CaseKey, "other");
        var conflict = Assert.Throws<AssessmentIssueException>(() =>
            ObservationExchange.ExportBatch(handle, [first, later], _ => s_expected));
        Assert.Equal(AssessmentIssueCodes.RecordConflict, conflict.Issue.Code);
        Assert.Equal("context.recordKey", conflict.Issue.Path);
        Assert.Equal(1, conflict.RowIndex);
        Assert.EndsWith("at row 1.", conflict.Message, StringComparison.Ordinal);
        conflict = Assert.Throws<AssessmentIssueException>(() => ObservationExchange.ExportBatch(handle, [first, first],
            i => i == 0 ? s_expected : new ExchangeScope("another-child", s_expected.SourceKey)));
        Assert.Equal(AssessmentIssueCodes.RecordConflict, conflict.Issue.Code);

        var batch = ObservationExchange.ExportBatch(handle, [first, later, first], i => i == 1 ? otherSource : s_expected);
        Assert.All(batch, row => Assert.Equal("1", row.Context.RecordKey));
        var report = ObservationExchange.ImportBatch(handle, batch, i => i == 1 ? otherSource : s_expected);
        Assert.Equal(3, report.ImportedCount);
        Assert.Equal(later, report.Rows[1].Imported!.Local);
    }

    [Fact]
    public void ExportNamesTheRowOfAnAnswerThatCannotBeExported()
    {
        var plain = Catalog().Resolve<SpeechClarity, byte>(s_independent.Id);
        var targeted = Catalog().Resolve<SpeechClarity, TestParameter, byte>(s_word.Id);
        var mismatch = Assert.Throws<AssessmentIssueException>(() => ObservationExchange.ExportBatch(plain,
            [s_independent.CreateObservation(SpeechClarity.Clear), s_prompted.CreateObservation(SpeechClarity.Clear)], _ => s_expected));
        Assert.Equal(AssessmentIssueCodes.MeasureMismatch, mismatch.Issue.Code);
        Assert.Equal(1, mismatch.RowIndex);
        Assert.EndsWith("at row 1.", mismatch.Issue.Message, StringComparison.Ordinal);

        var target = Assert.Throws<AssessmentIssueException>(() => ObservationExchange.ExportBatch(targeted,
            [s_word.CreateObservation(new TestParameter(ulong.MaxValue), SpeechClarity.Clear)], _ => s_expected));
        Assert.Equal(AssessmentIssueCodes.InvalidTarget, target.Issue.Code);
        Assert.Equal(0, target.RowIndex);
        Assert.EndsWith("at row 0.", target.Issue.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TargetedBatchRejectsEveryCopyWhenTheSameRecordNamesDifferentTargets()
    {
        var handle = Catalog().Resolve<SpeechClarity, TestParameter, byte>(s_word.Id);
        var first = new Observation<SpeechClarity, TestParameter>(ObservationId.FromInt64(42), s_time, null,
            s_word.Id, new TestParameter(0), SpeechClarity.Unclear);
        var other = new Observation<SpeechClarity, TestParameter>(first.Id, s_time, null,
            s_word.Id, new TestParameter(1), first.Value);
        var conflict = Assert.Throws<AssessmentIssueException>(() =>
            ObservationExchange.ExportBatch(handle, [first, other], _ => s_expected));
        Assert.Equal(AssessmentIssueCodes.RecordConflict, conflict.Issue.Code);
        var a = ObservationExchange.Export(handle, first, s_expected);
        var b = ObservationExchange.Export(handle, other, s_expected);
        var batch = Shared.ObservationBatch.Create(handle.Variable, a, a, b, a);
        var report = ObservationExchange.ImportBatch(handle, batch, _ => s_expected);

        Assert.Equal(4, report.IssueCounts[AssessmentIssueCodes.RecordConflict]);
        Assert.All(report.Rows, row => Assert.Null(row.Imported));
        Assert.Same(batch, report.Source);
        var untrusted = ObservationExchange.ImportBatch(handle, batch, i => i == 2 ? null : s_expected);
        Assert.Equal(3, untrusted.ImportedCount);
        Assert.Equal(AssessmentIssueCodes.UnknownScope, untrusted.Rows[2].Issue!.Code);
    }

    [Fact]
    public void AChangedResultOrContextConflictsEvenWhenTheCompactValueWouldMatch()
    {
        var handle = Catalog().Resolve<SpeechClarity, byte>(s_independent.Id);
        var v = handle.Variable;
        var later = new Shared.ObservationContext(s_expected.CaseKey, "3", Shared.EffectiveTime.At(s_time),
            s_expected.SourceKey, procedureKey: "independent", resultAt: s_time.AddMinutes(1));
        var batch = Shared.ObservationBatch.Create(v,
            Shared.Observation.RecordStored(v, Context("1"), (byte)10),
            Shared.Observation.RecordStored(v, Context("2"), (byte)10),
            Shared.Observation.RecordStored(v, Context("3"), (byte)10),
            Shared.Observation.RecordStored(v, Context("4"), (byte)10),
            Shared.Observation.RecordStored(v, Context("1"), (byte)90),
            Shared.Observation.Missing(v, Context("2"), Shared.MissingReason.Declined),
            Shared.Observation.RecordStored(v, later, (byte)10));
        var report = ObservationExchange.ImportBatch(handle, batch, _ => s_expected);
        Assert.Equal(6, report.IssueCounts[AssessmentIssueCodes.RecordConflict]);
        Assert.Equal(3, Assert.Single(report.Rows, r => r.Imported is not null).RowIndex);
    }

    // Another case's row can claim a trusted record key. It must fail alone, and for its scope.
    [Fact]
    public void ARowOutsideItsScopeCannotInvalidateAnotherRow()
    {
        var catalog = Catalog();
        var handle = catalog.Resolve<SpeechClarity, byte>(s_independent.Id);
        var v = handle.Variable;
        var intruder = new Shared.ObservationContext("another-child", "1", Shared.EffectiveTime.At(s_time),
            s_expected.SourceKey, procedureKey: "independent");
        var elsewhere = new Shared.ObservationContext(s_expected.CaseKey, "3", Shared.EffectiveTime.At(s_time),
            "other", procedureKey: "independent");
        var batch = Shared.ObservationBatch.Create(v,
            Shared.Observation.RecordStored(v, Context("1"), (byte)10),
            Shared.Observation.RecordStored(v, intruder, (byte)90),
            Shared.Observation.RecordStored(v, Context("2"), (byte)10),
            Shared.Observation.RecordStored(v, Context("2"), (byte)90),
            Shared.Observation.RecordStored(v, new("another-child", "2", intruder.Effective, s_expected.SourceKey,
                procedureKey: "independent"), (byte)10),
            Shared.Observation.RecordStored(v, elsewhere, (byte)10));
        string?[] expected =
        [
            null, AssessmentIssueCodes.ScopeMismatch, AssessmentIssueCodes.RecordConflict, AssessmentIssueCodes.RecordConflict,
            AssessmentIssueCodes.ScopeMismatch, AssessmentIssueCodes.ScopeMismatch,
        ];

        Assert.Equal(expected, ObservationExchange.ImportBatch(handle, batch, _ => s_expected).Rows.Select(r => r.Issue?.Code));

        // The manifest covers one source, so a dataset row from another fails even if the application expects it.
        var dataset = Shared.ObservationDataset.Create(catalog.Variables, batch);
        var report = ObservationExchange.ImportDataset(BindingManifest.Create(catalog, s_expected.SourceKey, 1), dataset,
            (_, i) => i == 5 ? new ExchangeScope(s_expected.CaseKey, "other") : s_expected);
        Assert.Equal(expected, report.Rows.Select(r => r.Issue?.Code));
    }

    // A file has its own instance of each definition. Comparing it for every row caused most of the allocation.
    [Fact]
    public void ImportComparesTheDefinitionOfAFileOnce()
    {
        const int count = 1000;
        var catalog = Catalog();
        var handle = catalog.Resolve<SpeechClarity, byte>(s_independent.Id);
        var original = Shared.ObservationBatch.Create(handle.Variable, Enumerable.Range(1, count).Select(i =>
            Shared.Observation.RecordStored(handle.Variable, Context(i.ToString(CultureInfo.InvariantCulture)), (byte)90)));
        using var stream = new MemoryStream();
        Shared.ObservationJson.WriteBatch(stream, original);
        stream.Position = 0;
        var restored = Shared.ObservationJson.ReadBatch<byte>(stream, VariableCatalog.Create(Catalog().Variables.Resolve<byte>(s_rating)),
            new Shared.ObservationJsonLimits((int)stream.Length, 12, count));
        Assert.NotSame(original.Definition, restored.Definition);

        long Allocated(Shared.ObservationBatch<byte> batch)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var report = ObservationExchange.ImportBatch(handle, batch, _ => s_expected);
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(count, report.ImportedCount);
            return bytes;
        }

        _ = Allocated(original);
        Assert.InRange(Allocated(restored) - Allocated(original), long.MinValue, 100 * count);
    }

    [Fact]
    public void DatasetChecksRecordIdentityAcrossDefinitionsAndBatchesAfterScopeValidation()
    {
        var count = new Measure<Count>(new Uri("https://example.org/count"), MeasurementLevel.Absolute, "Count", "Count");
        var catalog = MeasureCatalog.Create(s_shapes,
            MeasureBinding.SpeechClarity(s_independent, s_rating, "independent"),
            MeasureBinding.AbsoluteCount(count, new DefinitionId("count", 1), "count"));
        var rating = catalog.Variables.Resolve<byte>(s_rating);
        var counts = catalog.Resolve<Count, ulong>(count.Id).Variable;
        var ratings = Shared.ObservationBatch.Create(rating,
            Shared.Observation.RecordStored(rating, Context("1"), (byte)10),
            Shared.Observation.RecordStored(rating, Context("2"), (byte)90));
        var totals = Shared.ObservationBatch.Create(counts,
            Shared.Observation.RecordStored(counts, Context("1", "count"), 1UL),
            Shared.Observation.RecordStored(counts, Context("2", "count"), 2UL));
        var source = Shared.ObservationDataset.Create(catalog.Variables, ratings, totals);
        var calls = 0;
        var report = ObservationExchange.ImportDataset(BindingManifest.Create(catalog, s_expected.SourceKey, 1),
            source, (b, i) =>
            {
                calls++;
                return b == 1 && i == 1 ? new ExchangeScope("other", s_expected.SourceKey) : s_expected;
            });
        Assert.Equal(4, calls);
        Assert.Equal([AssessmentIssueCodes.RecordConflict, null, AssessmentIssueCodes.RecordConflict, AssessmentIssueCodes.ScopeMismatch], report.Rows.Select(r => r.Issue?.Code));
        Assert.Equal(1, report.ImportedCount);
        Assert.Equal(2, report.IssueCounts[AssessmentIssueCodes.RecordConflict]);
        Assert.Equal((1, 0), (report.Rows[2].BatchIndex, report.Rows[2].RowIndex));
        Assert.Same(source, report.Source);
    }

    [Fact]
    public void TargetedBatchesRetainAttemptsAndAllMissingRows()
    {
        var handle = Catalog().Resolve<SpeechClarity, TestParameter, byte>(s_word.Id);
        var word = new TestParameter(17);
        var first = s_word.CreateObservation(word, SpeechClarity.Unclear);
        var last = s_word.CreateObservation(word, SpeechClarity.Clear);
        var batch = ObservationExchange.ExportBatch(handle, [first, last], _ => s_expected);
        var report = ObservationExchange.ImportBatch(handle, batch, _ => s_expected);
        Assert.Equal(first.Id, report.Rows[0].Imported!.Local.Id);
        Assert.Equal(last.Id, report.Rows[1].Imported!.Local.Id);
        Assert.Equal(word, report.Rows[1].Imported!.Local.Parameter);
        var declined = Shared.Observation.Missing(handle.Variable, batch[0].Context, Shared.MissingReason.Declined);
        var missing = Shared.ObservationBatch.Create(handle.Variable, declined, declined);
        var skipped = ObservationExchange.ImportBatch(handle, missing, _ => s_expected);
        Assert.Equal(0, skipped.ImportedCount);
        Assert.Equal(2, skipped.RejectedCount);
        Assert.Same(missing, skipped.Source);
    }

    [Fact]
    public void EmptyBatchesStillRequireTheRightDefinition()
    {
        var handle = Catalog().Resolve<SpeechClarity, byte>(s_independent.Id);
        var empty = Shared.ObservationBatch.Create(handle.Variable);
        Assert.Empty(ObservationExchange.ImportBatch(handle, empty, _ => s_expected).Rows);
        var other = Variable.Numeric(new DefinitionId("other", 1), MeasurementScale.Absolute, new NumericDomain<byte>(0, 10));
        _ = Assert.Throws<ArgumentException>(() =>
            ObservationExchange.ImportBatch(handle, Shared.ObservationBatch.Create(other), _ => s_expected));
    }

    [Fact]
    public void MixedProtocolsAndTargetSchemesRoutePerRowWithoutReordering()
    {
        var catalog = Catalog();
        var manifest = BindingManifest.Create(catalog, "clinic", 7);
        var variable = catalog.Variables.Resolve<byte>(s_rating);
        var batch = Shared.ObservationBatch.Create(variable,
            Shared.Observation.RecordStored(variable, Context("1"), (byte)10),
            Shared.Observation.RecordStored(variable, Context("2", "prompted"), (byte)50),
            Shared.Observation.RecordStored(variable, Context("3", target: "word-v1:17"), (byte)90),
            Shared.Observation.RecordStored(variable, Context("4", "unknown"), (byte)90),
            Shared.Observation.RecordStored(variable, Context("5", target: "wrong:17"), (byte)10),
            Shared.Observation.RecordStored(variable, Context("6", target: "word-v1:017"), (byte)10));
        var source = Shared.ObservationDataset.Create(catalog.Variables, Shared.ObservationBatch.Create(variable), batch);
        var report = ObservationExchange.ImportDataset(manifest, source, (_, _) => s_expected);
        Assert.Same(source, report.Source);
        Assert.Equal(3, report.ImportedCount);
        Assert.Equal(3, report.RejectedCount);
        Assert.All(report.Rows, row => Assert.Equal(1, row.BatchIndex));
        var accepted = report.Rows[0];
        Assert.True(accepted.IsAccepted);
        Assert.Equal(s_independent.Id, accepted.Local.MeasureId);
        Assert.Null(accepted.Issue);
        Assert.Equal(s_prompted.Id, report.Rows[1].Local!.MeasureId);
        var local = Assert.IsType<Observation<SpeechClarity, TestParameter>>(report.Rows[2].Local);
        Assert.Equal(new TestParameter(17), local.Parameter);
        var rejected = report.Rows[3];
        Assert.False(rejected.IsAccepted);
        Assert.Equal(AssessmentIssueCodes.ProcedureMismatch, rejected.Issue.Code);
        Assert.Null(rejected.Local);
        Assert.Equal(2, report.IssueCounts[AssessmentIssueCodes.InvalidTarget]);
        Assert.Equal(5, report.Rows[5].RowIndex);
    }

    [Fact]
    public void AnAmbiguousRouteNeedsANarrowerTrustedCatalog()
    {
        var catalog = MeasureCatalog.Create(s_shapes,
            MeasureBinding.SpeechClarity(s_independent, s_rating, "independent"),
            MeasureBinding.SpeechClarity(s_prompted, s_rating, "independent"));
        var variable = catalog.Variables.Resolve<byte>(s_rating);
        var batch = Shared.ObservationBatch.Create(variable, Shared.Observation.RecordStored(variable, Context("1"), (byte)90));
        var source = Shared.ObservationDataset.Create(catalog.Variables, batch);
        var ambiguous = ObservationExchange.ImportDataset(BindingManifest.Create(catalog, "clinic", 1), source, (_, _) => s_expected);
        Assert.Null(ambiguous.Rows[0].Local);
        Assert.Equal(AssessmentIssueCodes.AmbiguousBinding, ambiguous.Rows[0].Issue!.Code);
        var manifest = BindingManifest.Create(Catalog(), "clinic", 2);
        Assert.Equal(1, ObservationExchange.ImportDataset(manifest, source, (_, _) => s_expected).ImportedCount);
        var wrong = ObservationExchange.ImportDataset(manifest, source, (_, _) => new ExchangeScope("other", "clinic"));
        Assert.Equal(AssessmentIssueCodes.ScopeMismatch, wrong.Rows[0].Issue!.Code);
        Assert.Equal(AssessmentIssueCodes.UnknownScope, ObservationExchange.ImportDataset(manifest, source, (_, _) => null).Rows[0].Issue!.Code);
    }

    [Fact]
    public void AConflictInAnUnusedDefinitionRejectsTheWholeFileBeforeCaseLookup()
    {
        var catalog = Catalog();
        var manifest = BindingManifest.Create(catalog, "clinic", 7);
        var variable = catalog.Variables.Resolve<byte>(s_rating);
        var other = Variable.Quantity(new DefinitionId("unknown", 1), MeasurementScale.Ratio,
            KnownUnits.Minute, new NumericDomain<decimal>(0, 10));
        var batch = Shared.ObservationBatch.Create(variable, Shared.Observation.RecordStored(variable, Context("1"), (byte)90));
        var dataset = Shared.ObservationDataset.Create(catalog.Variables.WithDefinitions(other), batch);
        var calls = 0;
        _ = Assert.Throws<ArgumentException>(() => ObservationExchange.ImportDataset(manifest, dataset, (_, _) =>
        {
            calls++;
            return s_expected;
        }));
        Assert.Equal(0, calls);
        var wrongType = Variable.Numeric(s_rating, MeasurementScale.Absolute, new NumericDomain<int>(0, 100));
        var incompatible = Shared.ObservationDataset.Create(VariableCatalog.Create(wrongType));
        _ = Assert.Throws<ArgumentException>(() => ObservationExchange.ImportDataset(manifest, incompatible, (_, _) => s_expected));
    }

    // Sources store this text beside their data, so its bytes must not change within format 1.
    [Fact]
    public async Task ManifestKeepsItsFormat1Text()
    {
        var duration = new Measure<Amount>(new Uri("https://example.org/practice"), MeasurementLevel.Ratio,
            "Practice", "How long?", unit: "min", isExtensive: true);
        var item = new Measure<Completeness, TextParameter>(new Uri("https://example.org/item"), MeasurementLevel.Ordinal,
            "Completeness", "Complete?");
        var shapes = s_shapes.WithShapes([ObservationShape.Create<Completeness, TextParameter>(MeasureType.CompletenessWord)]);
        var catalog = MeasureCatalog.Create(shapes,
            MeasureBinding.Completeness(item, new DefinitionId("complete", 1), "single", TargetCodec.Text("item-v1", id => new TextParameter(id))),
            MeasureBinding.Duration(duration, new DefinitionId("practice", 2), "timer", 240m)
                .WithAggregation(AggregationRule.DisjointDurations("session-v1")),
            MeasureBinding.SpeechClarity(s_word, s_rating, "single", TargetCodec.Integer("word-v1", id => new TestParameter(id))));
        using var stream = new MemoryStream();
        await BindingManifest.Create(catalog, "clinic", 7).WriteAsync(stream, Cancellation);

        const string expected = /*lang=json,strict*/ """
            {"format":1,"sourceKey":"clinic","catalogueRevision":7,"bindings":[
            {"measureId":402182678015,"uri":"https://example.org/word","discriminator":3012,
            "definitionKey":"clarity","definitionRevision":1,"procedureKey":"single",
            "extensive":false,"aggregation":"descriptive",
            "targetScheme":"word-v1","targetType":"integer","codecRevision":1},
            {"measureId":485725788073,"uri":"https://example.org/item","discriminator":4012,
            "definitionKey":"complete","definitionRevision":1,"procedureKey":"single",
            "extensive":false,"aggregation":"descriptive",
            "targetScheme":"item-v1","targetType":"text","codecRevision":1},
            {"measureId":940291229418,"uri":"https://example.org/practice","discriminator":2010,
            "definitionKey":"practice","definitionRevision":2,"procedureKey":"timer",
            "extensive":true,"aggregation":"disjointDurations","aggregationProtocol":"session-v1"}]}
            """;
        Assert.Equal(expected.ReplaceLineEndings(string.Empty), Encoding.UTF8.GetString(stream.ToArray()));
    }

    [Theory]
    [InlineData("\"format\":1", "\"format\":2")]
    [InlineData("\"format\":1,", "")]
    [InlineData("\"format\":1", "\"format\":1,\"format\":1")]
    [InlineData("\"catalogueRevision\":7", "\"catalogueRevision\":8")]
    [InlineData("\"codecRevision\":1", "\"codecRevision\":2")]
    [InlineData("\"clinic\"", "\"elsewhere\"")]
    [InlineData("\"word-v1\"", "\"other-v1\"")]
    [InlineData("\"discriminator\":", "\"clrType\":")]
    // JSON allows an escaped lone surrogate, which has no text value.
    [InlineData("\"clinic\"", "\"\\uD800\"")]
    [InlineData("\"format\":1", "\"\\uD800\":1,\"format\":1")]
    [InlineData("\"procedureKey\":", "\"\\uD800\":")]
    // It also allows an exponent too large for the comparison of two numbers.
    [InlineData("\"catalogueRevision\":7", "\"catalogueRevision\":1e99999999999")]
    public async Task ManifestMismatchRejectsBeforeReadingDataset(string original, string replacement)
    {
        var manifest = BindingManifest.Create(Catalog(), "clinic", 7);
        using var stream = new MemoryStream();
        await manifest.WriteAsync(stream, Cancellation);
        var json = Encoding.UTF8.GetString(stream.ToArray());
        Assert.Contains(original, json, StringComparison.Ordinal);
        using var edited = new MemoryStream(Encoding.UTF8.GetBytes(json.Replace(original, replacement, StringComparison.Ordinal)));
        using var data = new MemoryStream("invalid"u8.ToArray());
        _ = await Assert.ThrowsAnyAsync<JsonException>(() => ObservationExchange.ImportDatasetAsync(manifest, edited, 8192, 16,
            data, new Shared.ObservationDatasetLimits(100, 8, 3, 9, 2, 2), (_, _) => s_expected, Cancellation));
        Assert.Equal(0, data.Position);
    }

    // The writer would replace the surrogate, so two different keys would share a manifest.
    [Fact]
    public void ManifestRefusesAKeyThatJsonCannotHold()
    {
        _ = Assert.Throws<ArgumentException>("sourceKey", () => BindingManifest.Create(Catalog(), "clinic\uD800", 7));
        var procedure = MeasureCatalog.Create(s_shapes, MeasureBinding.SpeechClarity(s_independent, s_rating, "\uDC00"));
        _ = Assert.Throws<ArgumentException>("catalog", () => BindingManifest.Create(procedure, "clinic", 7));
        var scheme = MeasureCatalog.Create(s_shapes, MeasureBinding.SpeechClarity(s_word, s_rating, "independent",
            TargetCodec.Integer("word\uD800", id => new TestParameter(id))));
        _ = Assert.Throws<ArgumentException>("catalog", () => BindingManifest.Create(scheme, "clinic", 7));
        var minutes = new Measure<Amount>(new Uri("https://example.org/minutes"), MeasurementLevel.Ratio,
            "Practice", "How long?", unit: "min", isExtensive: true);
        var protocol = MeasureCatalog.Create(s_shapes, MeasureBinding.Duration(minutes, new DefinitionId("practice", 1), "timer", 240m)
            .WithAggregation(AggregationRule.DisjointDurations("session\uD800")));
        _ = Assert.Throws<ArgumentException>("catalog", () => BindingManifest.Create(protocol, "clinic", 7));
        Assert.Equal("clinic\U0001F600\uFFFD", BindingManifest.Create(Catalog(), "clinic\U0001F600\uFFFD", 7).SourceKey);
    }

    // The import looks up the scope of every row, then converts every row. It must stop during either.
    [Theory]
    [InlineData("scope 1", 1, 0)]
    [InlineData("scope 3", 3, 0)]
    [InlineData("target 1", 3, 1)]
    public async Task DatasetImportStopsAtTheNextRowWhenCanceled(string cancelAt, int expectedScopes, int expectedTargets)
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        int scopes = 0, targets = 0;
        void Reach(string step)
        {
            if (step == cancelAt)
            {
                source.Cancel();
            }
        }

        var catalog = MeasureCatalog.Create(s_shapes, MeasureBinding.SpeechClarity(s_word, s_rating, "independent",
            TargetCodec.Integer("word-v1", id =>
            {
                Reach($"target {++targets}");
                return new TestParameter(id);
            })));
        var manifest = BindingManifest.Create(catalog, "clinic", 7);
        var variable = catalog.Variables.Resolve<byte>(s_rating);
        var rows = Enumerable.Range(1, 3).Select(i =>
            Shared.Observation.RecordStored(variable, Context($"{i}", target: $"word-v1:{i}"), (byte)90));
        using var mapping = new MemoryStream();
        using var data = new MemoryStream();
        await manifest.WriteAsync(mapping, Cancellation);
        Shared.ObservationJson.WriteDataset(data,
            Shared.ObservationDataset.Create(catalog.Variables, Shared.ObservationBatch.Create(variable, rows)));
        mapping.Position = data.Position = 0;
        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ObservationExchange.ImportDatasetAsync(manifest,
            mapping, 8192, 8, data, new Shared.ObservationDatasetLimits(8192, 16, 1, 3, 1, 3), (_, _) =>
            {
                Reach($"scope {++scopes}");
                return s_expected;
            }, source.Token));
        Assert.Equal((expectedScopes, expectedTargets), (scopes, targets));
    }

    [Fact]
    public async Task DatasetImportNamesItsInvalidArguments()
    {
        var manifest = BindingManifest.Create(Catalog(), "clinic", 7);
        var limits = new Shared.ObservationDatasetLimits(100, 8, 3, 9, 2, 2);
        Task Import(Stream mapping, int bytes, int depth)
        {
            return ObservationExchange.ImportDatasetAsync(
            manifest, mapping, bytes, depth, Stream.Null, limits, (_, _) => s_expected, Cancellation);
        }

        _ = await Assert.ThrowsAsync<ArgumentNullException>("manifestSource", () => Import(null!, 1, 1));
        _ = await Assert.ThrowsAsync<ArgumentOutOfRangeException>("maxManifestBytes", () => Import(Stream.Null, 0, 1));
        _ = await Assert.ThrowsAsync<ArgumentOutOfRangeException>("maxManifestDepth", () => Import(Stream.Null, 1, 0));

        var other = Variable.Numeric(new DefinitionId("unknown", 1), MeasurementScale.Absolute, new NumericDomain<int>(0, 100));
        var dataset = Shared.ObservationDataset.Create(VariableCatalog.Create(other));
        _ = Assert.Throws<ArgumentException>("dataset", () => ObservationExchange.ImportDataset(manifest, dataset, (_, _) => s_expected));
    }

    [Fact]
    public async Task ManifestAcceptsAByteOrderMarkWithinTheByteLimit()
    {
        var manifest = BindingManifest.Create(Catalog(), "clinic", 7);
        using var stream = new MemoryStream();
        stream.Write(Encoding.UTF8.Preamble);
        await manifest.WriteAsync(stream, Cancellation);
        var bytes = checked((int)stream.Length);

        stream.Position = 0;
        await manifest.VerifyAsync(stream, bytes, 3, Cancellation);
        stream.Position = 0;
        _ = await Assert.ThrowsAnyAsync<JsonException>(() => manifest.VerifyAsync(stream, bytes - 1, 3, Cancellation));
    }

    [Fact]
    public async Task ManifestAndDatasetBudgetsAreIndependentAndCumulative()
    {
        var catalog = Catalog();
        var manifest = BindingManifest.Create(catalog, "clinic", 7);
        using var mapping = new MemoryStream();
        await manifest.WriteAsync(mapping, Cancellation);
        var bytes = (int)mapping.Length;
        mapping.Position = 0;
        await manifest.VerifyAsync(mapping, bytes, 3, Cancellation);
        mapping.Position = 0;
        _ = await Assert.ThrowsAnyAsync<JsonException>(() => manifest.VerifyAsync(mapping, bytes - 1, 3, Cancellation));
        mapping.Position = 0;
        _ = await Assert.ThrowsAnyAsync<JsonException>(() => manifest.VerifyAsync(mapping, bytes, 2, Cancellation));

        var variable = catalog.Variables.Resolve<byte>(s_rating);
        var batch = Shared.ObservationBatch.Create(variable, Shared.Observation.RecordStored(variable, Context("1"), (byte)90));
        var source = Shared.ObservationDataset.Create(catalog.Variables, batch, batch);
        using var data = new MemoryStream();
        Shared.ObservationJson.WriteDataset(data, source);
        var calls = 0;
        async Task<DatasetImport> Read(int maxRows, int maxBatches = 2)
        {
            data.Position = mapping.Position = 0;
            return await ObservationExchange.ImportDatasetAsync(manifest, mapping, bytes, 3, data,
                new Shared.ObservationDatasetLimits((int)data.Length, 16, 1, 3, maxBatches, maxRows), (_, _) =>
                {
                    calls++;
                    return s_expected;
                }, Cancellation).ConfigureAwait(true);
        }

        _ = await Assert.ThrowsAnyAsync<JsonException>(() => Read(1));
        _ = await Assert.ThrowsAnyAsync<JsonException>(() => Read(2, 1));
        Assert.Equal(0, calls);
        Assert.Equal(2, (await Read(2)).ImportedCount);
        Assert.Equal(2, calls);
    }

    [Theory]
    [InlineData("\"format\":1,", "")]
    [InlineData("\"format\":1", "\"format\":1,\"format\":1")]
    [InlineData("\"format\":1", "\"format\":2")]
    public void StandaloneBatchRequiresItsOwnVersion(string before, string after)
    {
        var catalog = Catalog();
        var variable = catalog.Variables.Resolve<byte>(s_rating);
        using var stream = new MemoryStream();
        Shared.ObservationJson.WriteBatch(stream, Shared.ObservationBatch.Create(variable));
        var json = Encoding.UTF8.GetString(stream.ToArray());
        Assert.Contains(before, json, StringComparison.Ordinal);
        using var changed = new MemoryStream(Encoding.UTF8.GetBytes(json.Replace(before, after, StringComparison.Ordinal)));
        _ = Assert.ThrowsAny<JsonException>(() => Shared.ObservationJson.ReadBatch<byte>(changed, catalog.Variables,
            new Shared.ObservationJsonLimits(1024, 12, 0)));
    }

    [Theory]
    [InlineData("\"format\":1,", "")]
    [InlineData("\"format\":1", "\"format\":1,\"format\":1")]
    [InlineData("\"format\":1", "\"format\":2")]
    [InlineData("\"value\":1.5", "\"value\":\"1.5\"")]
    [InlineData("\"value\":1.5", "\"value\":1.50000000000000000000000000001")]
    [InlineData("\"rows\":[", "\"format\":1,\"rows\":[")]
    public async Task MalformedDatasetFailsBeforeAnyScopeLookup(string before, string after)
    {
        var minutes = new Measure<Amount>(new Uri("https://example.org/minutes"),
            MeasurementLevel.Ratio, "Practice", "Duration", unit: "min", isExtensive: true);
        var catalog = MeasureCatalog.Create(s_shapes,
            MeasureBinding.Duration(minutes, new DefinitionId("duration", 1), "timer", 240m));
        var manifest = BindingManifest.Create(catalog, s_expected.SourceKey, 1);
        var handle = catalog.Resolve<Amount, decimal>(minutes.Id);
        var batch = ObservationExchange.ExportBatch(handle, [minutes.CreateObservation(new Amount(1.5m))], _ => s_expected);
        using var stream = new MemoryStream();
        Shared.ObservationJson.WriteDataset(stream, Shared.ObservationDataset.Create(catalog.Variables, batch));
        var json = Encoding.UTF8.GetString(stream.ToArray());
        Assert.Contains(before, json, StringComparison.Ordinal);
        using var changed = new MemoryStream(Encoding.UTF8.GetBytes(json.Replace(before, after, StringComparison.Ordinal)));
        using var metadata = new MemoryStream();
        await manifest.WriteAsync(metadata, Cancellation);
        metadata.Position = 0;
        var calls = 0;
        var error = await Assert.ThrowsAnyAsync<JsonException>(() => ObservationExchange.ImportDatasetAsync(manifest, metadata, 8192, 8,
            changed, new Shared.ObservationDatasetLimits(8192, 16, 1, 0, 1, 1), (_, _) =>
            {
                calls++;
                return s_expected;
            }, Cancellation));
        Assert.Equal(0, calls);
        if (before == "\"value\":1.5")
        {
            Assert.Equal("$.batches[0].rows[0].value", error.Path);
        }
    }

    [Fact]
    public async Task DatasetBudgetsCountUnusedDefinitionsAndAllTheirCategories()
    {
        var second = new DefinitionId("clarity", 2);
        var catalog = MeasureCatalog.Create(s_shapes,
            MeasureBinding.SpeechClarity(s_independent, s_rating, "independent"),
            MeasureBinding.SpeechClarity(s_prompted, second, "prompted"));
        var manifest = BindingManifest.Create(catalog, s_expected.SourceKey, 1);
        var dataset = Shared.ObservationDataset.Create(catalog.Variables);
        using var data = new MemoryStream();
        using var metadata = new MemoryStream();
        await manifest.WriteAsync(metadata, Cancellation);
        Shared.ObservationJson.WriteDataset(data, dataset);
        var bytes = checked((int)data.Length);
        async Task<DatasetImport> Read(int maxBytes, int depth, int definitions, int categories)
        {
            data.Position = metadata.Position = 0;
            return await ObservationExchange.ImportDatasetAsync(manifest, metadata, 8192, 8, data,
                new Shared.ObservationDatasetLimits(maxBytes, depth, definitions, categories, 0, 0), (_, _) => s_expected,
                Cancellation).ConfigureAwait(true);
        }

        Assert.Empty((await Read(bytes, 6, 2, 6)).Rows);
        _ = await Assert.ThrowsAnyAsync<JsonException>(() => Read(bytes - 1, 6, 2, 6));
        _ = await Assert.ThrowsAnyAsync<JsonException>(() => Read(bytes, 5, 2, 6));
        _ = await Assert.ThrowsAnyAsync<JsonException>(() => Read(bytes, 6, 1, 6));
        _ = await Assert.ThrowsAnyAsync<JsonException>(() => Read(bytes, 6, 2, 5));
        var outdated = BindingManifest.Create(Catalog(), s_expected.SourceKey, 1);
        _ = Assert.Throws<ArgumentException>(() => ObservationExchange.ImportDataset(outdated, dataset, (_, _) => s_expected));
    }
}

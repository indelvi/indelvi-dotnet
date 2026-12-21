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
    private static readonly ExchangeScope Expected = new("child", "clinic");
    private static readonly DateTimeOffset Time = DateTimeOffset.FromUnixTimeMilliseconds(1733011200000);
    private static readonly DefinitionId Rating = new("clarity", 1);
    private static readonly Measure<SpeechClarity> Independent = Clarity("independent");
    private static readonly Measure<SpeechClarity> Prompted = Clarity("prompted");
    private static readonly Measure<SpeechClarity, TestParameter> Word = new(new Uri("https://example.org/word"),
        MeasurementLevel.Ordinal, "Clarity", "Word clarity");
    private static readonly ObservationShapeRegistry Shapes = ObservationShapeRegistry.Default.WithShapes(
        [ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.SpeechClarityWord)]);

    private static Measure<SpeechClarity> Clarity(string suffix) => new(new Uri("https://example.org/" + suffix),
        MeasurementLevel.Ordinal, "Clarity", "Clear?");

    private static MeasureCatalogue Catalogue() => MeasureCatalogue.Create(Shapes,
        MeasureBinding.SpeechClarity(Independent, Rating, "independent"),
        MeasureBinding.SpeechClarity(Prompted, Rating, "prompted"),
        MeasureBinding.SpeechClarity(Word, Rating, "independent", TargetCodec.Integer("word-v1", id => new TestParameter(id))));

    private static Shared.ObservationContext Context(string key, string procedure = "independent", string? target = null) =>
        new(Expected.CaseKey, key, Shared.EffectiveTime.At(Time), Expected.SourceKey, target, procedure);

    [Fact]
    public void StandaloneBatchPreservesPositionsAndIndependentScopes()
    {
        var catalogue = Catalogue();
        var handle = catalogue.Resolve<SpeechClarity, byte>(Independent.Id);
        var local = new Observation<SpeechClarity>(ObservationId.FromInt64(1), Time, null, Independent.Id, SpeechClarity.Clear);
        var exported = ObservationExchange.ExportBatch(handle, [local, local], _ => Expected);
        Assert.Equal(2, exported.Count);
        var variable = handle.Variable;
        var source = Shared.ObservationBatch.Create(variable,
            exported[0], Shared.Observation.Missing(variable, Context("2"), Shared.MissingReason.Declined),
            exported[1], Shared.Observation.RecordStored(variable, Context("3", "prompted"), (byte)50),
            Shared.Observation.RecordStored(variable, Context("4"), (byte)10));

        using var stream = new MemoryStream();
        Shared.ObservationJson.WriteBatch(stream, source);
        stream.Position = 0;
        var restored = Shared.ObservationJson.ReadBatch<byte>(stream, catalogue.Variables,
            new Shared.ObservationJsonLimits((int)stream.Length, 12, 5));
        var report = ObservationExchange.ImportBatch(handle, restored, i => i == 2 ? null : Expected);
        Assert.Same(restored, report.Source);
        Assert.Equal(2, report.ImportedCount);
        Assert.Equal(3, report.RejectedCount);
        Assert.Equal(1, report.IssueCounts["MissingResult"]);
        Assert.Equal([0, 1, 2, 3, 4], report.Rows.Select(r => r.RowIndex));
        Assert.Equal(local, report.Rows[0].Imported!.Local);
        Assert.Equal("MissingResult", report.Rows[1].Issue!.Code);
        Assert.Equal(Shared.MissingReason.Declined, report.Source[1].Reason);
        Assert.Equal("UnknownScope", report.Rows[2].Issue!.Code);
        Assert.Equal("ProcedureMismatch", report.Rows[3].Issue!.Code);
        Assert.Equal(SpeechClarity.Unclear, report.Rows[4].Imported!.Local.Value);
        Assert.All(report.Rows, r => Assert.NotEqual(r.Issue is null, r.Imported is null));
    }

    [Fact]
    public void ExportRejectsConflictsButKeepsRetransmissionsAndSeparateSourceNamespaces()
    {
        var handle = Catalogue().Resolve<SpeechClarity, byte>(Independent.Id);
        var first = new Observation<SpeechClarity>(ObservationId.FromInt64(1), Time, null, Independent.Id, SpeechClarity.Clear);
        var later = new Observation<SpeechClarity>(first.Id, Time.AddSeconds(1), null, Independent.Id, first.Value);
        var otherSource = new ExchangeScope(Expected.CaseKey, "other");
        Assert.Throws<ArgumentException>(() => ObservationExchange.ExportBatch(handle, [first, later], _ => Expected));
        Assert.Throws<ArgumentException>(() => ObservationExchange.ExportBatch(handle, [first, first],
            i => i == 0 ? Expected : new ExchangeScope("another-child", Expected.SourceKey)));

        var batch = ObservationExchange.ExportBatch(handle, [first, later, first], i => i == 1 ? otherSource : Expected);
        Assert.All(batch, row => Assert.Equal("1", row.Context.RecordKey));
        var report = ObservationExchange.ImportBatch(handle, batch, i => i == 1 ? otherSource : Expected);
        Assert.Equal(3, report.ImportedCount);
        Assert.Equal(later, report.Rows[1].Imported!.Local);
    }

    [Fact]
    public void TargetedBatchRejectsEveryCopyWhenTheSameRecordNamesDifferentTargets()
    {
        var handle = Catalogue().Resolve<SpeechClarity, TestParameter, byte>(Word.Id);
        var first = new Observation<SpeechClarity, TestParameter>(ObservationId.FromInt64(42), Time, null,
            Word.Id, new TestParameter(0), SpeechClarity.Unclear);
        var other = new Observation<SpeechClarity, TestParameter>(first.Id, Time, null,
            Word.Id, new TestParameter(1), first.Value);
        Assert.Throws<ArgumentException>(() => ObservationExchange.ExportBatch(handle, [first, other], _ => Expected));
        var a = ObservationExchange.Export(handle, first, Expected);
        var b = ObservationExchange.Export(handle, other, Expected);
        var batch = Shared.ObservationBatch.Create(handle.Variable, a, a, b, a);
        var report = ObservationExchange.ImportBatch(handle, batch, _ => Expected);

        Assert.Equal(4, report.IssueCounts["RecordConflict"]);
        Assert.All(report.Rows, row => Assert.Null(row.Imported));
        Assert.Same(batch, report.Source);
        var untrusted = ObservationExchange.ImportBatch(handle, batch, i => i == 2 ? null : Expected);
        Assert.Equal(3, untrusted.ImportedCount);
        Assert.Equal("UnknownScope", untrusted.Rows[2].Issue!.Code);
    }

    [Fact]
    public void AChangedResultOrContextConflictsEvenWhenTheCompactValueWouldMatch()
    {
        var handle = Catalogue().Resolve<SpeechClarity, byte>(Independent.Id);
        var v = handle.Variable;
        var later = new Shared.ObservationContext(Expected.CaseKey, "3", Shared.EffectiveTime.At(Time),
            Expected.SourceKey, procedureKey: "independent", resultAt: Time.AddMinutes(1));
        var batch = Shared.ObservationBatch.Create(v,
            Shared.Observation.RecordStored(v, Context("1"), (byte)10),
            Shared.Observation.RecordStored(v, Context("2"), (byte)10),
            Shared.Observation.RecordStored(v, Context("3"), (byte)10),
            Shared.Observation.RecordStored(v, Context("4"), (byte)10),
            Shared.Observation.RecordStored(v, Context("1"), (byte)90),
            Shared.Observation.Missing(v, Context("2"), Shared.MissingReason.Declined),
            Shared.Observation.RecordStored(v, later, (byte)10));
        var report = ObservationExchange.ImportBatch(handle, batch, _ => Expected);
        Assert.Equal(6, report.IssueCounts["RecordConflict"]);
        Assert.Equal(3, Assert.Single(report.Rows, r => r.Imported is not null).RowIndex);
    }

    [Fact]
    public void DatasetChecksRecordIdentityAcrossDefinitionsAndBatchesAfterScopeValidation()
    {
        var count = new Measure<Count>(new Uri("https://example.org/count"), MeasurementLevel.Absolute, "Count", "Count");
        var catalogue = MeasureCatalogue.Create(Shapes,
            MeasureBinding.SpeechClarity(Independent, Rating, "independent"),
            MeasureBinding.AbsoluteCount(count, new DefinitionId("count", 1), "count"));
        var rating = catalogue.Variables.Resolve<byte>(Rating);
        var counts = catalogue.Resolve<Count, ulong>(count.Id).Variable;
        var ratings = Shared.ObservationBatch.Create(rating,
            Shared.Observation.RecordStored(rating, Context("1"), (byte)10),
            Shared.Observation.RecordStored(rating, Context("2"), (byte)90));
        var totals = Shared.ObservationBatch.Create(counts,
            Shared.Observation.RecordStored(counts, Context("1", "count"), 1UL),
            Shared.Observation.RecordStored(counts, Context("2", "count"), 2UL));
        var source = Shared.ObservationDataset.Create(catalogue.Variables, ratings, totals);
        int calls = 0;
        var report = ObservationExchange.ImportDataset(BindingManifest.Create(catalogue, Expected.SourceKey, 1),
            source, (b, i) =>
            {
                calls++;
                return b == 1 && i == 1 ? new ExchangeScope("other", Expected.SourceKey) : Expected;
            });
        Assert.Equal(4, calls);
        Assert.Equal(["RecordConflict", null, "RecordConflict", "ScopeMismatch"], report.Rows.Select(r => r.Issue?.Code));
        Assert.Equal(1, report.ImportedCount);
        Assert.Equal(2, report.IssueCounts["RecordConflict"]);
        Assert.Equal((1, 0), (report.Rows[2].BatchIndex, report.Rows[2].RowIndex));
        Assert.Same(source, report.Source);
    }

    [Fact]
    public void TargetedBatchesRetainAttemptsAndAllMissingRows()
    {
        var handle = Catalogue().Resolve<SpeechClarity, TestParameter, byte>(Word.Id);
        var word = new TestParameter(17);
        var first = Word.CreateObservation(word, SpeechClarity.Unclear);
        var last = Word.CreateObservation(word, SpeechClarity.Clear);
        var batch = ObservationExchange.ExportBatch(handle, [first, last], _ => Expected);
        var report = ObservationExchange.ImportBatch(handle, batch, _ => Expected);
        Assert.Equal(first.Id, report.Rows[0].Imported!.Local.Id);
        Assert.Equal(last.Id, report.Rows[1].Imported!.Local.Id);
        Assert.Equal(word, report.Rows[1].Imported!.Local.Parameter);
        var declined = Shared.Observation.Missing(handle.Variable, batch[0].Context, Shared.MissingReason.Declined);
        var missing = Shared.ObservationBatch.Create(handle.Variable, declined, declined);
        var skipped = ObservationExchange.ImportBatch(handle, missing, _ => Expected);
        Assert.Equal(0, skipped.ImportedCount);
        Assert.Equal(2, skipped.RejectedCount);
        Assert.Same(missing, skipped.Source);
    }

    [Fact]
    public void EmptyBatchesStillRequireTheRightDefinition()
    {
        var handle = Catalogue().Resolve<SpeechClarity, byte>(Independent.Id);
        var empty = Shared.ObservationBatch.Create(handle.Variable);
        Assert.Empty(ObservationExchange.ImportBatch(handle, empty, _ => Expected).Rows);
        var other = Variable.Numeric(new DefinitionId("other", 1), MeasurementScale.Absolute, new NumericDomain<byte>(0, 10));
        Assert.Throws<ArgumentException>(() =>
            ObservationExchange.ImportBatch(handle, Shared.ObservationBatch.Create(other), _ => Expected));
    }

    [Fact]
    public void MixedProtocolsAndTargetSchemesRoutePerRowWithoutReordering()
    {
        var catalogue = Catalogue();
        var manifest = BindingManifest.Create(catalogue, "clinic", 7);
        var variable = catalogue.Variables.Resolve<byte>(Rating);
        var batch = Shared.ObservationBatch.Create(variable,
            Shared.Observation.RecordStored(variable, Context("1"), (byte)10),
            Shared.Observation.RecordStored(variable, Context("2", "prompted"), (byte)50),
            Shared.Observation.RecordStored(variable, Context("3", target: "word-v1:17"), (byte)90),
            Shared.Observation.RecordStored(variable, Context("4", "unknown"), (byte)90),
            Shared.Observation.RecordStored(variable, Context("5", target: "wrong:17"), (byte)10),
            Shared.Observation.RecordStored(variable, Context("6", target: "word-v1:017"), (byte)10));
        var source = Shared.ObservationDataset.Create(catalogue.Variables, Shared.ObservationBatch.Create(variable), batch);
        var report = ObservationExchange.ImportDataset(manifest, source, (_, _) => Expected);
        Assert.Same(source, report.Source);
        Assert.Equal(3, report.ImportedCount);
        Assert.Equal(3, report.RejectedCount);
        Assert.All(report.Rows, row => Assert.Equal(1, row.BatchIndex));
        Assert.Equal(Independent.Id, report.Rows[0].Local!.MeasureId);
        Assert.Equal(Prompted.Id, report.Rows[1].Local!.MeasureId);
        var local = Assert.IsType<Observation<SpeechClarity, TestParameter>>(report.Rows[2].Local);
        Assert.Equal(new TestParameter(17), local.Parameter);
        Assert.Equal("ProcedureMismatch", report.Rows[3].Issue!.Code);
        Assert.Equal(2, report.IssueCounts["InvalidTarget"]);
        Assert.Equal(5, report.Rows[5].RowIndex);
    }

    [Fact]
    public void AnAmbiguousRouteNeedsANarrowerTrustedCatalogue()
    {
        var catalogue = MeasureCatalogue.Create(Shapes,
            MeasureBinding.SpeechClarity(Independent, Rating, "independent"),
            MeasureBinding.SpeechClarity(Prompted, Rating, "independent"));
        var variable = catalogue.Variables.Resolve<byte>(Rating);
        var batch = Shared.ObservationBatch.Create(variable, Shared.Observation.RecordStored(variable, Context("1"), (byte)90));
        var source = Shared.ObservationDataset.Create(catalogue.Variables, batch);
        var ambiguous = ObservationExchange.ImportDataset(BindingManifest.Create(catalogue, "clinic", 1), source, (_, _) => Expected);
        Assert.Null(ambiguous.Rows[0].Local);
        Assert.Equal("AmbiguousBinding", ambiguous.Rows[0].Issue!.Code);
        var manifest = BindingManifest.Create(Catalogue(), "clinic", 2);
        Assert.Equal(1, ObservationExchange.ImportDataset(manifest, source, (_, _) => Expected).ImportedCount);
        var wrong = ObservationExchange.ImportDataset(manifest, source, (_, _) => new ExchangeScope("other", "clinic"));
        Assert.Equal("ScopeMismatch", wrong.Rows[0].Issue!.Code);
        Assert.Equal("UnknownScope", ObservationExchange.ImportDataset(manifest, source, (_, _) => null).Rows[0].Issue!.Code);
    }

    [Fact]
    public void AConflictInAnUnusedDefinitionRejectsTheWholeFileBeforeCaseLookup()
    {
        var catalogue = Catalogue();
        var manifest = BindingManifest.Create(catalogue, "clinic", 7);
        var variable = catalogue.Variables.Resolve<byte>(Rating);
        var other = Variable.Quantity(new DefinitionId("unknown", 1), MeasurementScale.Ratio,
            KnownUnits.Minute, new NumericDomain<decimal>(0, 10));
        var batch = Shared.ObservationBatch.Create(variable, Shared.Observation.RecordStored(variable, Context("1"), (byte)90));
        var dataset = Shared.ObservationDataset.Create(catalogue.Variables.WithDefinitions(other), batch);
        int calls = 0;
        Assert.Throws<ArgumentException>(() => ObservationExchange.ImportDataset(manifest, dataset, (_, _) =>
        {
            calls++;
            return Expected;
        }));
        Assert.Equal(0, calls);
        var wrongType = Variable.Numeric(Rating, MeasurementScale.Absolute, new NumericDomain<int>(0, 100));
        var incompatible = Shared.ObservationDataset.Create(VariableCatalogue.Create(wrongType));
        Assert.Throws<ArgumentException>(() => ObservationExchange.ImportDataset(manifest, incompatible, (_, _) => Expected));
    }

    // Sources store this text beside their data, so its bytes must not change within format 1.
    [Fact]
    public void ManifestKeepsItsFormat1Text()
    {
        var duration = new Measure<Amount>(new Uri("https://example.org/practice"), MeasurementLevel.Ratio,
            "Practice", "How long?", unit: "min", isExtensive: true);
        var catalogue = MeasureCatalogue.Create(Shapes,
            MeasureBinding.SpeechClarity(Word, Rating, "single", TargetCodec.Integer("word-v1", id => new TestParameter(id))),
            MeasureBinding.Duration(duration, new DefinitionId("practice", 2), "timer", 240m)
                .WithAggregation(AggregationRule.DisjointDurations("session-v1")));
        using var stream = new MemoryStream();
        BindingManifest.Create(catalogue, "clinic", 7).Write(stream);

        const string expected = """
            {"format":1,"sourceKey":"clinic","catalogueRevision":7,"bindings":[
            {"measureId":402182678015,"uri":"https://example.org/word","discriminator":3012,
            "definitionKey":"clarity","definitionRevision":1,"procedureKey":"single",
            "extensive":false,"aggregation":"descriptive",
            "targetScheme":"word-v1","targetType":"integer","codecRevision":1},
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
    public void ManifestMismatchRejectsBeforeReadingDataset(string original, string replacement)
    {
        var manifest = BindingManifest.Create(Catalogue(), "clinic", 7);
        using var stream = new MemoryStream();
        manifest.Write(stream);
        var json = Encoding.UTF8.GetString(stream.ToArray());
        Assert.Contains(original, json, StringComparison.Ordinal);
        using var edited = new MemoryStream(Encoding.UTF8.GetBytes(json.Replace(original, replacement, StringComparison.Ordinal)));
        using var data = new MemoryStream("invalid"u8.ToArray());
        Assert.ThrowsAny<JsonException>(() => ObservationExchange.ImportDataset(manifest, edited, 8192, 16,
            data, new Shared.ObservationDatasetLimits(100, 8, 3, 9, 2, 2), (_, _) => Expected));
        Assert.Equal(0, data.Position);
    }

    [Fact]
    public void DatasetImportNamesItsInvalidArguments()
    {
        var manifest = BindingManifest.Create(Catalogue(), "clinic", 7);
        var limits = new Shared.ObservationDatasetLimits(100, 8, 3, 9, 2, 2);
        void Import(Stream mapping, int bytes, int depth) =>
            ObservationExchange.ImportDataset(manifest, mapping, bytes, depth, Stream.Null, limits, (_, _) => Expected);

        Assert.Throws<ArgumentNullException>("manifestSource", () => Import(null!, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>("maxManifestBytes", () => Import(Stream.Null, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>("maxManifestDepth", () => Import(Stream.Null, 1, 0));

        var other = Variable.Numeric(new DefinitionId("unknown", 1), MeasurementScale.Absolute, new NumericDomain<int>(0, 100));
        var dataset = Shared.ObservationDataset.Create(VariableCatalogue.Create(other));
        Assert.Throws<ArgumentException>("dataset", () => ObservationExchange.ImportDataset(manifest, dataset, (_, _) => Expected));
    }

    [Fact]
    public void ManifestAndDatasetBudgetsAreIndependentAndCumulative()
    {
        var catalogue = Catalogue();
        var manifest = BindingManifest.Create(catalogue, "clinic", 7);
        using var mapping = new MemoryStream();
        manifest.Write(mapping);
        int bytes = (int)mapping.Length;
        mapping.Position = 0;
        manifest.Verify(mapping, bytes, 3);
        mapping.Position = 0;
        Assert.ThrowsAny<JsonException>(() => manifest.Verify(mapping, bytes - 1, 3));
        mapping.Position = 0;
        Assert.ThrowsAny<JsonException>(() => manifest.Verify(mapping, bytes, 2));

        var variable = catalogue.Variables.Resolve<byte>(Rating);
        var batch = Shared.ObservationBatch.Create(variable, Shared.Observation.RecordStored(variable, Context("1"), (byte)90));
        var source = Shared.ObservationDataset.Create(catalogue.Variables, batch, batch);
        using var data = new MemoryStream();
        Shared.ObservationJson.WriteDataset(data, source);
        int calls = 0;
        DatasetImport Read(int maxRows, int maxBatches = 2)
        {
            data.Position = mapping.Position = 0;
            return ObservationExchange.ImportDataset(manifest, mapping, bytes, 3, data,
                new Shared.ObservationDatasetLimits((int)data.Length, 16, 1, 3, maxBatches, maxRows), (_, _) =>
                {
                    calls++;
                    return Expected;
                });
        }

        Assert.ThrowsAny<JsonException>(() => Read(1));
        Assert.ThrowsAny<JsonException>(() => Read(2, 1));
        Assert.Equal(0, calls);
        Assert.Equal(2, Read(2).ImportedCount);
        Assert.Equal(2, calls);
    }

    [Theory]
    [InlineData("\"format\":1,", "")]
    [InlineData("\"format\":1", "\"format\":1,\"format\":1")]
    [InlineData("\"format\":1", "\"format\":2")]
    public void StandaloneBatchRequiresItsOwnVersion(string before, string after)
    {
        var catalogue = Catalogue();
        var variable = catalogue.Variables.Resolve<byte>(Rating);
        using var stream = new MemoryStream();
        Shared.ObservationJson.WriteBatch(stream, Shared.ObservationBatch.Create(variable));
        var json = Encoding.UTF8.GetString(stream.ToArray());
        Assert.Contains(before, json, StringComparison.Ordinal);
        using var changed = new MemoryStream(Encoding.UTF8.GetBytes(json.Replace(before, after, StringComparison.Ordinal)));
        Assert.ThrowsAny<JsonException>(() => Shared.ObservationJson.ReadBatch<byte>(changed, catalogue.Variables,
            new Shared.ObservationJsonLimits(1024, 12, 0)));
    }

    [Theory]
    [InlineData("\"format\":1,", "")]
    [InlineData("\"format\":1", "\"format\":1,\"format\":1")]
    [InlineData("\"format\":1", "\"format\":2")]
    [InlineData("\"value\":1.5", "\"value\":\"1.5\"")]
    [InlineData("\"value\":1.5", "\"value\":1.50000000000000000000000000001")]
    [InlineData("\"rows\":[", "\"format\":1,\"rows\":[")]
    public void MalformedDatasetFailsBeforeAnyScopeLookup(string before, string after)
    {
        var minutes = new Measure<Amount>(new Uri("https://example.org/minutes"),
            MeasurementLevel.Ratio, "Practice", "Duration", unit: "min", isExtensive: true);
        var catalogue = MeasureCatalogue.Create(Shapes,
            MeasureBinding.Duration(minutes, new DefinitionId("duration", 1), "timer", 240m));
        var manifest = BindingManifest.Create(catalogue, Expected.SourceKey, 1);
        var handle = catalogue.Resolve<Amount, decimal>(minutes.Id);
        var batch = ObservationExchange.ExportBatch(handle, [minutes.CreateObservation(new Amount(1.5m))], _ => Expected);
        using var stream = new MemoryStream();
        Shared.ObservationJson.WriteDataset(stream, Shared.ObservationDataset.Create(catalogue.Variables, batch));
        var json = Encoding.UTF8.GetString(stream.ToArray());
        Assert.Contains(before, json, StringComparison.Ordinal);
        using var changed = new MemoryStream(Encoding.UTF8.GetBytes(json.Replace(before, after, StringComparison.Ordinal)));
        using var metadata = new MemoryStream();
        manifest.Write(metadata);
        metadata.Position = 0;
        int calls = 0;
        var error = Assert.ThrowsAny<JsonException>(() => ObservationExchange.ImportDataset(manifest, metadata, 8192, 8,
            changed, new Shared.ObservationDatasetLimits(8192, 16, 1, 0, 1, 1), (_, _) =>
            {
                calls++;
                return Expected;
            }));
        Assert.Equal(0, calls);
        if (before == "\"value\":1.5") Assert.Equal("$.batches[0].rows[0].value", error.Path);
    }

    [Fact]
    public void DatasetBudgetsCountUnusedDefinitionsAndAllTheirCategories()
    {
        var second = new DefinitionId("clarity", 2);
        var catalogue = MeasureCatalogue.Create(Shapes,
            MeasureBinding.SpeechClarity(Independent, Rating, "independent"),
            MeasureBinding.SpeechClarity(Prompted, second, "prompted"));
        var manifest = BindingManifest.Create(catalogue, Expected.SourceKey, 1);
        var dataset = Shared.ObservationDataset.Create(catalogue.Variables);
        using var data = new MemoryStream();
        using var metadata = new MemoryStream();
        manifest.Write(metadata);
        Shared.ObservationJson.WriteDataset(data, dataset);
        var bytes = checked((int)data.Length);
        DatasetImport Read(int maxBytes, int depth, int definitions, int categories)
        {
            data.Position = metadata.Position = 0;
            return ObservationExchange.ImportDataset(manifest, metadata, 8192, 8, data,
                new Shared.ObservationDatasetLimits(maxBytes, depth, definitions, categories, 0, 0), (_, _) => Expected);
        }

        Assert.Empty(Read(bytes, 6, 2, 6).Rows);
        Assert.ThrowsAny<JsonException>(() => Read(bytes - 1, 6, 2, 6));
        Assert.ThrowsAny<JsonException>(() => Read(bytes, 5, 2, 6));
        Assert.ThrowsAny<JsonException>(() => Read(bytes, 6, 1, 6));
        Assert.ThrowsAny<JsonException>(() => Read(bytes, 6, 2, 5));
        var outdated = BindingManifest.Create(Catalogue(), Expected.SourceKey, 1);
        Assert.Throws<ArgumentException>(() => ObservationExchange.ImportDataset(outdated, dataset, (_, _) => Expected));
    }
}

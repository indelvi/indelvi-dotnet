// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Observations;
using Indelvi.Speech;

namespace Indelvi.Elements;

public sealed class ObservationShapeRegistryTests
{
    private const string StoredId = "3840829473618409";
    private const long StoredTime = 1733011200000;

    private static readonly ObservationShapeRegistry s_registry = LanguageObservationShapes.Registry;

    private static readonly JsonSerializerOptions s_reflectedOptions = new()
    {
        TypeInfoResolver = LanguageObservationShapes.AddTo(new DefaultJsonTypeInfoResolver()),
    };

    private static readonly JsonSerializerOptions s_sourceGeneratedOptions = new()
    {
        TypeInfoResolver = LanguageObservationShapes.AddTo(JsonContext.Default),
    };

    public static TheoryData<string> Resolvers => new("reflection", "source-generated");

    /// <summary>
    /// Stored documents carry these numbers, so they must not change.
    /// </summary>
    [Theory]
    [InlineData(111, typeof(Binary), typeof(SpeechSound))]
    [InlineData(112, typeof(Binary), typeof(WordId))]
    [InlineData(113, typeof(Binary), typeof(SentenceId))]
    [InlineData(114, typeof(Binary), typeof(ChecklistItemId))]
    [InlineData(1011, typeof(BehaviorFrequency), typeof(SpeechSound))]
    [InlineData(1012, typeof(BehaviorFrequency), typeof(WordId))]
    [InlineData(1013, typeof(BehaviorFrequency), typeof(SentenceId))]
    [InlineData(1014, typeof(BehaviorFrequency), typeof(ChecklistItemId))]
    [InlineData(3011, typeof(SpeechClarity), typeof(SpeechSound))]
    [InlineData(3012, typeof(SpeechClarity), typeof(WordId))]
    [InlineData(3013, typeof(SpeechClarity), typeof(SentenceId))]
    [InlineData(3014, typeof(SpeechClarity), typeof(ChecklistItemId))]
    [InlineData(4011, typeof(Completeness), typeof(SpeechSound))]
    [InlineData(4012, typeof(Completeness), typeof(WordId))]
    [InlineData(4013, typeof(Completeness), typeof(SentenceId))]
    [InlineData(4014, typeof(Completeness), typeof(ChecklistItemId))]
    public void LanguageShapes_KeepTheirStoredDiscriminators(int discriminator, Type valueType, Type parameterType)
    {
        var shape = Assert.Single(LanguageObservationShapes.Shapes, s => (int)s.MeasureType == discriminator);

        Assert.Equal(valueType, shape.ValueType);
        Assert.Equal(parameterType, shape.ParameterType);
    }

    [Fact]
    public void ForParameter_WithWordId_ReturnsOnlyWordMeasureTypes()
    {
        Assert.Equal(
            [
                MeasureType.BinaryWord, MeasureType.BehaviorFrequencyWord, MeasureType.SpeechClarityWord,
                MeasureType.CompletenessWord,
            ],
            s_registry.ForParameter<WordId>());
    }

    [Fact]
    public void ForParameter_WithChecklistItemId_ReturnsOnlyChecklistItemMeasureTypes()
    {
        Assert.Equal(
            [
                MeasureType.BinaryChecklistItem, MeasureType.BehaviorFrequencyChecklistItem,
                MeasureType.SpeechClarityChecklistItem, MeasureType.CompletenessChecklistItem,
            ],
            s_registry.ForParameter<ChecklistItemId>());
    }

    [Fact]
    public void ForParameter_WithSpeechSound_ReturnsOnlySpeechSoundMeasureTypes()
    {
        Assert.Equal(
            [
                MeasureType.BinarySpeechSound, MeasureType.BehaviorFrequencySpeechSound,
                MeasureType.SpeechClaritySpeechSound, MeasureType.CompletenessSpeechSound,
            ],
            s_registry.ForParameter<SpeechSound>());
    }

    [Fact]
    public void ForParameter_WithAParameterTypeNoShapeTakes_ReturnsEmpty()
    {
        Assert.Empty(s_registry.ForParameter<WordMeaningId>());
        Assert.Empty(ObservationShapeRegistry.Default.ForParameter<WordId>());
    }

    /// <summary>
    /// These identifiers share one range, <see cref="LanguageIds"/>, so only the measure type tells them apart.
    /// </summary>
    [Fact]
    public void The_language_parameter_types_share_no_measure_type()
    {
        var words = s_registry.ForParameter<WordId>();
        var sentences = s_registry.ForParameter<SentenceId>();
        var items = s_registry.ForParameter<ChecklistItemId>();

        Assert.Empty(words.Intersect(sentences));
        Assert.Empty(words.Intersect(items));
        Assert.Empty(sentences.Intersect(items));
    }

    [Fact]
    public void No_measure_type_is_reachable_from_two_parameter_types()
    {
        // A filter on a value and its measure types is exact only if each measure type has one parameter type.
        var reachable = s_registry.ForParameter<WordId>()
            .Concat(s_registry.ForParameter<SentenceId>())
            .Concat(s_registry.ForParameter<ChecklistItemId>())
            .Concat(s_registry.ForParameter<SpeechSound>())
            .ToArray();

        Assert.Equal(reachable.Length, reachable.Distinct().Count());
        Assert.DoesNotContain(MeasureType.Unknown, reachable);
    }

    [Fact]
    public void TryGetShape_FindsOnlyARegisteredShape()
    {
        Assert.True(s_registry.TryGetShape(MeasureType.CompletenessSentence, out var shape));
        Assert.Equal(typeof(Observation<Completeness, SentenceId>), shape.ObservationDerivedType);
        Assert.Equal(typeof(Measure<Completeness, SentenceId>), shape.MeasureDerivedType);

        Assert.False(ObservationShapeRegistry.Default.TryGetShape(MeasureType.CompletenessSentence, out _));
    }

    [Fact]
    public void Observation_WithoutTheRegistry_RefusesALanguageShape()
    {
        var json = WordDocument(WordId.GetRandomId().ToUInt64());

        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Observation>(json));
    }

    [Fact]
    public void CreateJsonOptions_RefusesANullResolver()
    {
        _ = Assert.Throws<ArgumentNullException>("resolver", () => LanguageObservationShapes.CreateJsonOptions(null!));
    }

    [Theory]
    [MemberData(nameof(Resolvers))]
    public void CreateJsonOptions_RefusesTwoWordsForOneObservation(string resolver)
    {
        var json = WordDocument(LanguageIds.MinIdValue);
        var duplicate = json.Replace("\"p\":", "\"p\":999999999999,\"p\":", StringComparison.Ordinal);
        var options = resolver == "reflection"
            ? LanguageObservationShapes.CreateJsonOptions(new DefaultJsonTypeInfoResolver())
            : LanguageJson.Options;
        var info = options.GetTypeInfo<Observation>();

        Assert.False(options.RespectRequiredConstructorParameters);
        _ = Assert.IsType<Observation<Binary, WordId>>(JsonSerializer.Deserialize(json, info));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(duplicate, info));
    }

    /// <summary>
    /// A word and a checklist item that share a number are stored with the same <c>p</c>. Each document reads
    /// back as its own shape and writes back unchanged, and a filter on <c>p</c> and <c>d</c> finds only one.
    /// </summary>
    /// <param name="resolver">The resolver the options use.</param>
    [Theory]
    [MemberData(nameof(Resolvers))]
    public void A_word_and_an_item_that_share_a_number_stay_apart(string resolver)
    {
        var options = GetOptions(resolver);
        var number = WordId.GetRandomId().ToUInt64();
        string[] documents = [WordDocument(number), ItemDocument(number)];

        var word = Assert.IsType<Observation<Binary, WordId>>(
            JsonSerializer.Deserialize<Observation>(documents[0], options));
        var item = Assert.IsType<Observation<Binary, ChecklistItemId>>(
            JsonSerializer.Deserialize<Observation>(documents[1], options));

        Assert.Equal(WordId.FromUInt64(number), word.Parameter);
        Assert.Equal(ChecklistItemId.FromUInt64(number), item.Parameter);

        Assert.Equal(documents[0], JsonSerializer.Serialize<Observation>(word, options));
        Assert.Equal(documents[1], JsonSerializer.Serialize<Observation>(item, options));

        Assert.Equal([documents[0]], Filter<WordId>(documents, number));
        Assert.Equal([documents[1]], Filter<ChecklistItemId>(documents, number));
    }

    /// <summary>
    /// The type info of a list's elements comes through the options, so the shapes work in a list too.
    /// </summary>
    /// <param name="resolver">The resolver the options use.</param>
    [Theory]
    [MemberData(nameof(Resolvers))]
    public void A_list_of_language_observations_reads_and_writes(string resolver)
    {
        var options = GetOptions(resolver);
        var number = WordId.GetRandomId().ToUInt64();
        var json = string.Concat("[", WordDocument(number), ",", ItemDocument(number), "]");

        var observations = JsonSerializer.Deserialize<List<Observation>>(json, options);

        Assert.NotNull(observations);
        Assert.Collection(
            observations,
            static o => _ = Assert.IsType<Observation<Binary, WordId>>(o),
            static o => _ = Assert.IsType<Observation<Binary, ChecklistItemId>>(o));
        Assert.Equal(json, JsonSerializer.Serialize(observations, options));
    }

    [Theory]
    [MemberData(nameof(Resolvers))]
    public void A_shape_without_a_parameter_still_reads_and_writes(string resolver)
    {
        var options = GetOptions(resolver);
        var json = Document(MeasureType.Binary, TestMeasures.BinaryMeasure.Id, parameter: null);

        var observation = Assert.IsType<Observation<Binary>>(JsonSerializer.Deserialize<Observation>(json, options));

        Assert.Equal(json, JsonSerializer.Serialize<Observation>(observation, options));
    }

    [Theory]
    [MemberData(nameof(Resolvers))]
    public void A_language_measure_reads_back_as_its_shape(string resolver)
    {
        var options = GetOptions(resolver);
        var json = JsonSerializer.Serialize<Measure>(TestMeasures.CompletenessWordMeasure, options);

        Assert.StartsWith("""{"type":4012,""", json, StringComparison.Ordinal);
        _ = Assert.IsType<Measure<Completeness, WordId>>(JsonSerializer.Deserialize<Measure>(json, options));
    }

    [Fact]
    public void BothFactories_KeepTheApplicationsMetadataForATypeThatBothResolversKnow()
    {
        var own = new DefaultJsonTypeInfoResolver();
        own.Modifiers.Add(static info =>
        {
            if (info.Type == typeof(Observation<Binary, WordId>))
            {
                info.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
            }
        });
        var options = new JsonSerializerOptions { TypeInfoResolver = LanguageObservationShapes.AddTo(own) };

        Assert.Equal(
            JsonUnmappedMemberHandling.Disallow,
            options.GetTypeInfo<Observation<Binary, WordId>>().UnmappedMemberHandling);
        Assert.Equal(
            JsonUnmappedMemberHandling.Disallow,
            LanguageObservationShapes.CreateJsonOptions(own)
                .GetTypeInfo<Observation<Binary, WordId>>().UnmappedMemberHandling);
    }

    private static JsonSerializerOptions GetOptions(string resolver)
    {
        return resolver == "reflection" ? s_reflectedOptions : s_sourceGeneratedOptions;
    }

    private static string WordDocument(ulong number)
    {
        return Document(MeasureType.BinaryWord, TestMeasures.BinaryWordMeasure.Id, number);
    }

    private static string ItemDocument(ulong number)
    {
        return Document(MeasureType.BinaryChecklistItem, TestMeasures.BinaryChecklistItemMeasure.Id, number);
    }

    // The stored form: the discriminator first, then the members in their declared order.
    private static string Document(MeasureType measureType, MeasureId measureId, ulong? parameter)
    {
        var p = parameter is { } value
            ? string.Create(CultureInfo.InvariantCulture, $"\"p\":{value},")
            : string.Empty;

        return string.Create(
            CultureInfo.InvariantCulture,
            $$"""{"d":{{(int)measureType}},"i":{{StoredId}},"t":{{StoredTime}},"m":{{measureId.ToUInt64()}},{{p}}"v":"1"}""");
    }

    private static string[] Filter<TParam>(string[] documents, ulong parameter)
        where TParam : struct, IEquatable<TParam>
    {
        var measureTypes = s_registry.ForParameter<TParam>().Select(static t => (int)t).ToArray();

        return
        [
            .. documents.Where(document =>
            {
                using var json = JsonDocument.Parse(document);
                return json.RootElement.GetProperty("p").GetUInt64() == parameter
                    && measureTypes.Contains(json.RootElement.GetProperty("d").GetInt32());
            }),
        ];
    }
}

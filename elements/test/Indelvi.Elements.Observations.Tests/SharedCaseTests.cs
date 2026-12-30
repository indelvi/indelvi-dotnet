// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Axiotypic;
using Axiotypic.Globalization;
using Indelvi.Observations;
using Indelvi.Speech;

namespace Indelvi.Elements;

/// <summary>
/// Checks the cases in <c>SharedCases</c>, which libraries in other languages copy.
/// </summary>
/// <remarks>
/// Applications store this JSON and these identifiers. A case that has to change here changes what those libraries
/// read and write too.
/// </remarks>
public sealed class SharedCaseTests
{
    // A misspelled property in a file is an error, and so is a missing one.
    private static readonly JsonSerializerOptions s_caseOptions =
        new(JsonSerializerOptions.Strict) { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static readonly JsonSerializerOptions[] s_options =
        [LanguageJson.Options, LanguageObservationShapes.CreateJsonOptions(new DefaultJsonTypeInfoResolver())];

    private static readonly Dictionary<string, JsonCase<ObservationFields>> s_observations =
        ReadFile<JsonCaseFile<ObservationFields>>("observations.json").Cases.ToDictionary(static c => c.Name);

    private static readonly Dictionary<string, JsonCase<MeasureFields>> s_measures =
        ReadFile<JsonCaseFile<MeasureFields>>("measures.json").Cases.ToDictionary(static c => c.Name);

    private static readonly IdentifierFile s_identifiers = ReadFile<IdentifierFile>("identifiers.json");

    private static readonly Dictionary<object, string> s_ratingNames = new()
    {
        [BehaviorFrequency.Never] = "Never",
        [BehaviorFrequency.Emerging] = "Emerging",
        [BehaviorFrequency.Developing] = "Developing",
        [BehaviorFrequency.Achieved] = "Achieved",
        [SpeechClarity.Unclear] = "Unclear",
        [SpeechClarity.Developing] = "Developing",
        [SpeechClarity.Clear] = "Clear",
        [Completeness.Partial] = "Partial",
        [Completeness.Developing] = "Developing",
        [Completeness.Complete] = "Complete",
    };

    public static TheoryData<string> ObservationNames => [.. s_observations.Keys];

    public static TheoryData<string> MeasureNames => [.. s_measures.Keys];

    public static TheoryData<string> WordMeaningNames => [.. s_identifiers.WordMeanings.Select(static c => c.Name)];

    public static TheoryData<string> WordNames => [.. s_identifiers.Words.Select(static c => c.Name)];

    public static TheoryData<string> SentenceMeaningNames =>
        [.. s_identifiers.SentenceMeanings.Select(static c => c.Name)];

    public static TheoryData<string> SentenceNames => [.. s_identifiers.Sentences.Select(static c => c.Name)];

    public static TheoryData<string> ChecklistItemNames => [.. s_identifiers.ChecklistItems.Select(static c => c.Name)];

    [Theory]
    [MemberData(nameof(ObservationNames))]
    public void AnObservation_IsReadAndWrittenAsTheCaseSays(string name)
    {
        Check<Observation, ObservationFields>(s_observations[name], static (expected, observation) =>
        {
            Assert.Equal(expected.Type, GetTypeName(observation, static s => s.ObservationDerivedType));
            Assert.Equal(expected.Id, observation.Id.ToUInt64());
            Assert.Equal(expected.Time, observation.Time);
            Assert.Equal(expected.Recorded, observation.Recorded);
            Assert.Equal(expected.Measure, observation.MeasureId.ToUInt64());
            Assert.Equal(GetJson(expected.Parameter), GetJson(((IObservation)observation).Parameter));
            Assert.Equal(GetJson(expected.Value), GetJson(((IObservation)observation).Value));
        });
    }

    [Theory]
    [MemberData(nameof(MeasureNames))]
    public void AMeasure_IsReadAndWrittenAsTheCaseSays(string name)
    {
        Check<Measure, MeasureFields>(s_measures[name], static (expected, measure) =>
        {
            var actual = new MeasureFields(
                GetTypeName(measure, static s => s.MeasureDerivedType),
                measure.Id.ToUInt64(),
                measure.Uri.OriginalString,
                measure.MeasurementLevel.ToString(),
                measure.Name,
                measure.Statement,
                measure.Sequence,
                measure.Unit,
                measure.IsExtensive);

            Assert.Equal(expected, actual);
        });
    }

    [Fact]
    public void EveryMeasureType_HasAnObservationAndItsMeasure()
    {
        var measures = s_measures.Values.Select(static c => c.Reads).OfType<MeasureFields>().ToLookup(static m => m.Type);
        var observations =
            s_observations.Values.Select(static c => c.Reads).OfType<ObservationFields>().ToLookup(static o => o.Type);

        Assert.All(LanguageObservationShapes.Registry.Shapes, shape =>
        {
            var type = shape.MeasureType.ToString();
            Assert.Contains(observations[type], o => measures[type].Any(m => m.Id == o.Measure));
        });
    }

    [Theory]
    [MemberData(nameof(WordMeaningNames))]
    public void AWordMeaning_HasTheIdentifierInItsCase(string name)
    {
        var c = s_identifiers.WordMeanings.Single(c => c.Name == name);
        var tag = c.TreebankTag is null ? (AsciiString?)null : (AsciiString)c.TreebankTag;

        CheckIdentifier(
            c, () => WordMeaningId.FromWordMeaning(c.Label, (AsciiString)c.PartOfSpeech, tag).ToUInt64());
    }

    [Theory]
    [MemberData(nameof(WordNames))]
    public void AWord_HasTheIdentifierInItsCase(string name)
    {
        var c = s_identifiers.Words.Single(c => c.Name == name);
        var language = LanguageTag.FromString(c.Language);

        CheckIdentifier(c, () => WordId.FromWord(new WordMeaningId(c.Meaning), c.Word, language).ToUInt64());
    }

    [Theory]
    [MemberData(nameof(SentenceMeaningNames))]
    public void ASentenceMeaning_HasTheIdentifierInItsCase(string name)
    {
        var c = s_identifiers.SentenceMeanings.Single(c => c.Name == name);

        CheckIdentifier(c, () => SentenceMeaningId.FromDefinition(c.Definition).ToUInt64());
    }

    [Theory]
    [MemberData(nameof(SentenceNames))]
    public void ASentence_HasTheIdentifierInItsCase(string name)
    {
        var c = s_identifiers.Sentences.Single(c => c.Name == name);
        var language = LanguageTag.FromString(c.Language);

        CheckIdentifier(
            c, () => SentenceId.FromSentence(new SentenceMeaningId(c.Meaning), language, c.Sentence).ToUInt64());
    }

    [Theory]
    [MemberData(nameof(ChecklistItemNames))]
    public void AChecklistItem_HasTheIdentifierInItsCase(string name)
    {
        var c = s_identifiers.ChecklistItems.Single(c => c.Name == name);

        CheckIdentifier(c, () => ChecklistItemId.FromReference(c.Reference).ToUInt64());
    }

    private static T ReadFile<T>(string name)
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SharedCases", name));
        return JsonSerializer.Deserialize<T>(json, s_caseOptions)!;
    }

    private static void Check<T, TFields>(JsonCase<TFields> @case, Action<TFields, T> checkFields)
        where T : class
        where TFields : class
    {
        Assert.NotEqual(@case.Rejected, @case.Reads is not null);

        foreach (var options in s_options)
        {
            if (@case.Reads is null)
            {
                _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<T>(@case.Json, options));
                continue;
            }

            var value = JsonSerializer.Deserialize<T>(@case.Json, options);

            Assert.NotNull(value);
            checkFields(@case.Reads, value);
            Assert.Equal(@case.Writes ?? @case.Json, JsonSerializer.Serialize(value, options));
        }
    }

    private static void CheckIdentifier(IdentifierCase @case, Func<ulong> derive)
    {
        Assert.NotEqual(@case.Rejected, @case.Id is not null);

        if (@case.Id is { } id)
        {
            Assert.Equal(id, derive());
        }
        else
        {
            _ = Assert.Throws<ArgumentOutOfRangeException>(() => derive());
        }
    }

    private static string GetTypeName(object value, Func<ObservationShape, Type> getType)
    {
        return LanguageObservationShapes.Registry.Shapes.Single(s => getType(s) == value.GetType()).MeasureType.ToString();
    }

    // The JSON of a value or a parameter in a case, which has the meaning of the value and not its code.
    private static string? GetJson(object? value)
    {
        return value switch
        {
            null => null,
            JsonElement element => JsonSerializer.Serialize(element),
            Binary binary => binary.ToBoolean() ? "true" : "false",
            Count count => count.GetCount().ToString(CultureInfo.InvariantCulture),
            Amount amount => amount.GetAmount().ToString(CultureInfo.InvariantCulture),
            SpeechSound sound => JsonSerializer.Serialize(sound),
            IObservationParameter parameter => parameter.GetIntegerId().ToString(CultureInfo.InvariantCulture),
            _ => $"\"{s_ratingNames[value]}\"",
        };
    }

    private sealed record JsonCaseFile<TFields>(string Description, JsonCase<TFields>[] Cases)
        where TFields : class;

    private sealed record JsonCase<TFields>(
        string Name, string Json, string? Writes = null, TFields? Reads = null, bool Rejected = false)
        where TFields : class;

    private sealed record ObservationFields(
        string Type,
        ulong Id,
        DateTimeOffset Time,
        ulong Measure,
        JsonElement Value,
        DateTimeOffset? Recorded = null,
        JsonElement? Parameter = null);

    private sealed record MeasureFields(
        string Type,
        ulong Id,
        string Uri,
        string Level,
        string Name,
        string Statement,
        uint Sequence,
        string? Unit,
        bool Extensive);

    private sealed record IdentifierFile(
        string Description,
        WordMeaningCase[] WordMeanings,
        WordCase[] Words,
        SentenceMeaningCase[] SentenceMeanings,
        SentenceCase[] Sentences,
        ChecklistItemCase[] ChecklistItems);

    private abstract record IdentifierCase(string Name, ulong? Id, bool Rejected);

    private sealed record WordMeaningCase(
        string Name, string Label, string PartOfSpeech, string? TreebankTag = null, ulong? Id = null, bool Rejected = false)
        : IdentifierCase(Name, Id, Rejected);

    private sealed record WordCase(
        string Name, ulong Meaning, string Word, string Language, ulong? Id = null, bool Rejected = false)
        : IdentifierCase(Name, Id, Rejected);

    private sealed record SentenceMeaningCase(string Name, string Definition, ulong? Id = null, bool Rejected = false)
        : IdentifierCase(Name, Id, Rejected);

    private sealed record SentenceCase(
        string Name, ulong Meaning, string Language, string Sentence, ulong? Id = null, bool Rejected = false)
        : IdentifierCase(Name, Id, Rejected);

    private sealed record ChecklistItemCase(string Name, string Reference, ulong? Id = null, bool Rejected = false)
        : IdentifierCase(Name, Id, Rejected);
}

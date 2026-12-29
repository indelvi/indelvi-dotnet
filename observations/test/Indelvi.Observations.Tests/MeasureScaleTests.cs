// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

/// <summary>
/// Tests the level, unit and extensive rules that a <see cref="Measure"/> enforces.
/// </summary>
public sealed class MeasureScaleTests
{
    private static readonly Uri s_uri = new("https://example.test/measures/scale-measure");

    [Fact]
    public void A_measure_rejects_a_level_stronger_than_its_values_support()
    {
        var ex = Assert.Throws<ArgumentException>(
            () => new Measure<SpeechClarity>(s_uri, MeasurementLevel.Interval, "Clarity", "[subject] speaks clearly"));

        Assert.Equal("measurementLevel", ex.ParamName);
        Assert.Contains("'interval'", ex.Message, StringComparison.Ordinal);
        Assert.Contains("'ordinal'", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_measure_with_a_parameter_rejects_a_level_stronger_than_its_values_support()
    {
        var ex = Assert.Throws<ArgumentException>(
            () => new Measure<Binary, TestParameter>(s_uri, MeasurementLevel.Absolute, "Sound", "[subject] says it"));

        Assert.Equal("measurementLevel", ex.ParamName);
    }

    [Fact]
    public void A_measure_rejects_a_stronger_level_when_built_with_an_explicit_id()
    {
        var id = MeasureId.FromUri(s_uri);

        var ex = Assert.Throws<ArgumentException>(
            () => Measure<Completeness>.FromStoredDefinition(id, s_uri, MeasurementLevel.Ratio, "Complete", "[subject] completes", 0));

        Assert.Equal("measurementLevel", ex.ParamName);
    }

    [Fact]
    public void A_measure_rejects_an_uninitialized_level()
    {
        var ex = Assert.Throws<ArgumentException>(
            () => new Measure<Count>(s_uri, default, "Words", "[subject] says words"));

        Assert.Equal("measurementLevel", ex.ParamName);
    }

    [Fact]
    public void A_measure_accepts_a_level_weaker_than_its_values_support()
    {
        var ordinal = new Measure<Count>(s_uri, MeasurementLevel.Ordinal, "Words", "[subject] says words");
        var binary = new Measure<Binary>(s_uri, MeasurementLevel.Ordinal, "Sits", "[subject] can sit unsupported");

        Assert.Equal(MeasurementLevel.Ordinal, ordinal.MeasurementLevel);
        Assert.Equal(MeasurementLevel.Ordinal, binary.MeasurementLevel);
    }

    [Fact]
    public void A_count_can_declare_every_level()
    {
        Assert.All(
            MeasurementLevel.All,
            level =>
            {
                var unit = level == MeasurementLevel.Interval || level == MeasurementLevel.Ratio ? "{word}" : null;
                var measure = new Measure<Count>(s_uri, level, "Words", "[subject] says words", unit: unit);

                Assert.Equal(level, measure.MeasurementLevel);
            });
    }

    [Theory]
    [InlineData("interval")]
    [InlineData("ratio")]
    public void A_new_interval_or_ratio_measure_needs_a_unit(string levelName)
    {
        var level = MeasurementLevel.Parse(levelName, CultureInfo.InvariantCulture);

        var ex = Assert.Throws<ArgumentException>(
            () => new Measure<Amount>(s_uri, level, "Practice", "[subject] practices"));

        Assert.Equal("unit", ex.ParamName);

        var measure = new Measure<Amount>(s_uri, level, "Practice", "[subject] practices", unit: "min");

        Assert.Equal("min", measure.Unit);
    }

    [Theory]
    [InlineData("nominal")]
    [InlineData("ordinal")]
    [InlineData("absolute")]
    public void A_measure_below_interval_or_at_absolute_has_no_unit(string levelName)
    {
        var level = MeasurementLevel.Parse(levelName, CultureInfo.InvariantCulture);

        var ex = Assert.Throws<ArgumentException>(
            () => new Measure<Count>(s_uri, level, "Words", "[subject] says words", unit: "{word}"));

        Assert.Equal("unit", ex.ParamName);
        Assert.Null(new Measure<Count>(s_uri, level, "Words", "[subject] says words").Unit);
    }

    [Fact]
    public void A_new_measure_needs_a_unit_exactly_when_its_level_requires_one()
    {
        Assert.All(
            MeasurementLevel.All,
            level =>
            {
                var withoutUnit = Record.Exception(
                    () => new Measure<Count>(s_uri, level, "Words", "[subject] says words"));
                var withUnit = Record.Exception(
                    () => new Measure<Count>(s_uri, level, "Words", "[subject] says words", unit: "{word}"));

                Assert.Equal(level.RequiresUnit, withoutUnit is ArgumentException);
                Assert.Equal(level.RequiresUnit, withUnit is null);
            });
    }

    [Fact]
    public void A_stored_measure_rebuilt_with_its_id_may_lack_a_unit_at_any_level()
    {
        var id = MeasureId.FromUri(s_uri);

        Assert.All(
            MeasurementLevel.All,
            level => Assert.Null(Measure<Count>.FromStoredDefinition(id, s_uri, level, "Words", "[subject] says words", 0).Unit));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("m s")]
    [InlineData("min\t")]
    [InlineData("\u00b0C")]
    [InlineData("kg\u007f")]
    public void A_measure_rejects_a_unit_that_is_not_printable_ascii_without_spaces(string unit)
    {
        Assert.False(Measure.IsValidUnit(unit));

        var ex = Assert.Throws<ArgumentException>(
            () => new Measure<Amount>(s_uri, MeasurementLevel.Ratio, "Practice", "[subject] practices", unit: unit));

        Assert.Equal("unit", ex.ParamName);
    }

    [Theory]
    [InlineData("min")]
    [InlineData("kg")]
    [InlineData("m/s2")]
    [InlineData("{word}/min")]
    [InlineData("Cel")]
    [InlineData("10*3/uL")]
    [InlineData("%")]
    public void A_ucum_code_is_a_valid_unit(string unit)
    {
        Assert.True(Measure.IsValidUnit(unit));
    }

    [Fact]
    public void A_unit_is_at_most_the_maximum_length()
    {
        Assert.Equal(64, Measure.MaxUnitLength);
        var longest = new string('m', Measure.MaxUnitLength);
        var tooLong = longest + "m";
        Assert.True(Measure.IsValidUnit(longest));
        Assert.False(Measure.IsValidUnit(tooLong));
        Assert.False(Measure.IsValidUnit(null));

        var measure = new Measure<Amount>(s_uri, MeasurementLevel.Ratio, "Practice", "[subject] practices", unit: longest);
        Assert.Equal(longest, measure.Unit);
        _ = Assert.Throws<ArgumentException>("unit",
            () => new Measure<Amount>(s_uri, MeasurementLevel.Ratio, "Practice", "[subject] practices", unit: tooLong));
    }

    [Theory]
    [InlineData("nominal")]
    [InlineData("ordinal")]
    [InlineData("interval")]
    public void Only_a_ratio_or_absolute_measure_can_be_extensive(string levelName)
    {
        var level = MeasurementLevel.Parse(levelName, CultureInfo.InvariantCulture);
        var unit = level == MeasurementLevel.Interval ? "min" : null;

        var ex = Assert.Throws<ArgumentException>(
            () => new Measure<Count>(s_uri, level, "Words", "[subject] says words", unit: unit, isExtensive: true));

        Assert.Equal("isExtensive", ex.ParamName);
    }

    [Fact]
    public void A_ratio_or_absolute_measure_can_be_extensive()
    {
        var minutes = new Measure<Amount>(
            s_uri,
            MeasurementLevel.Ratio,
            "Practice",
            "[subject] practices",
            unit: "min",
            isExtensive: true);
        var words = new Measure<Count>(
            s_uri,
            MeasurementLevel.Absolute,
            "Words",
            "[subject] says words",
            isExtensive: true);

        Assert.True(minutes.IsExtensive);
        Assert.True(words.IsExtensive);
        Assert.False(new Measure<Count>(s_uri, MeasurementLevel.Absolute, "Words", "[subject] says words").IsExtensive);
    }

    [Fact]
    public void The_interface_exposes_the_unit_and_whether_values_add()
    {
        var measure = new Measure<Amount>(
            s_uri,
            MeasurementLevel.Ratio,
            "Practice",
            "[subject] practices",
            unit: "min",
            isExtensive: true);

        var definition = Assert.IsAssignableFrom<IMeasure>(measure);
        Assert.Equal("min", definition.Unit);
        Assert.True(definition.IsExtensive);
    }

    [Fact]
    public void The_unit_and_extensive_round_trip_through_json()
    {
        var measure = new Measure<Amount>(
            s_uri,
            MeasurementLevel.Ratio,
            "Practice",
            "[subject] practices",
            unit: "min",
            isExtensive: true);

        var json = JsonSerializer.Serialize<Measure>(measure);

        Assert.Contains("\"level\":\"ratio\"", json, StringComparison.Ordinal);
        Assert.Contains("\"unit\":\"min\"", json, StringComparison.Ordinal);
        Assert.Contains("\"extensive\":true", json, StringComparison.Ordinal);

        var read = Assert.IsType<Measure<Amount>>(JsonSerializer.Deserialize<Measure>(json));

        Assert.Equal("min", read.Unit);
        Assert.True(read.IsExtensive);
        AssertJson.Roundtrip(measure, JsonContext.Default);
    }

    [Fact]
    public void A_measure_without_a_unit_or_extensive_writes_neither()
    {
        var json = JsonSerializer.Serialize<Measure>(TestMeasures.SpeechClarityMeasure);

        Assert.DoesNotContain("\"unit\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"extensive\"", json, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(OldLevelNames))]
    public void A_definition_with_each_of_the_twelve_old_level_names_still_reads(
        string oldName,
        MeasurementLevel expected)
    {
        // A count supports every level, so each old name reads without tripping the level check.
        var json = OldDefinition(TestMeasures.CountMeasure, "ordinal", oldName);

        var read = Assert.IsType<Measure<Count>>(JsonSerializer.Deserialize<Measure>(json));

        Assert.Equal(expected, read.MeasurementLevel);
        Assert.Equal(TestMeasures.CountMeasure.Id, read.Id);
        Assert.Null(read.Unit);
        Assert.False(read.IsExtensive);
    }

    [Theory]
    [MemberData(nameof(OldLevelNames))]
    public void A_definition_with_an_old_level_name_reads_through_the_generated_context(
        string oldName,
        MeasurementLevel expected)
    {
        var current = JsonSerializer.Serialize(TestMeasures.CountMeasure, typeof(Measure<Count>), JsonContext.Default);

        Assert.Contains("\"level\":\"ordinal\"", current, StringComparison.Ordinal);

        var json = current.Replace("\"level\":\"ordinal\"", $"\"level\":\"{oldName}\"", StringComparison.Ordinal);
        var read = Assert.IsType<Measure<Count>>(
            JsonSerializer.Deserialize(json, typeof(Measure<Count>), JsonContext.Default));

        Assert.Equal(expected, read.MeasurementLevel);
    }

    [Fact]
    public void A_retired_level_name_reads_only_inside_a_measure()
    {
        var json = OldDefinition(TestMeasures.CountMeasure, "ordinal", "extensive_ratio");

        Assert.Equal(MeasurementLevel.Ratio, JsonSerializer.Deserialize<Measure>(json)!.MeasurementLevel);
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MeasurementLevel>("\"extensive_ratio\""));
        _ = Assert.Throws<JsonException>(
            () => JsonSerializer.Deserialize<LevelHolder>("""{"Level":"extensive_ratio"}"""));
        Assert.Equal(
            MeasurementLevel.Ratio,
            JsonSerializer.Deserialize<LevelHolder>("""{"Level":"ratio"}""")!.Level);
    }

    [Fact]
    public void There_are_twelve_old_level_names()
    {
        Assert.Equal(12, OldLevelNames.Select(static row => row.Data.Item1).Distinct().Count());
    }

    [Theory]
    [InlineData("amount")]
    [InlineData("extensive_ratio")]
    [InlineData("derived_ratio")]
    [InlineData("interval")]
    public void An_old_definition_at_interval_or_ratio_reads_without_a_unit(string oldName)
    {
        // TestMeasures.AmountMeasure carries a unit, so strip it as an old definition would.
        var json = OldDefinition(TestMeasures.AmountMeasure, "interval", oldName)
            .Replace(",\"unit\":\"min\"", string.Empty, StringComparison.Ordinal);

        Assert.DoesNotContain("unit", json, StringComparison.Ordinal);

        var read = Assert.IsType<Measure<Amount>>(JsonSerializer.Deserialize<Measure>(json));

        Assert.True(read.MeasurementLevel.SupportsDifferences);
        Assert.Null(read.Unit);
    }

    [Theory]
    [InlineData("binary", "nominal")]
    [InlineData("log_interval", "ordinal")]
    [InlineData("graded_membership", "ordinal")]
    [InlineData("cyclic_ratio", "nominal")]
    public void An_old_name_that_reads_as_a_weaker_level_is_valid_for_a_category(string oldName, string expected)
    {
        var json = OldDefinition(TestMeasures.SpeechClarityMeasure, "ordinal", oldName);

        var read = Assert.IsType<Measure<SpeechClarity>>(JsonSerializer.Deserialize<Measure>(json));

        Assert.Equal(expected, read.MeasurementLevel.ToString());
        Assert.Contains($"\"level\":\"{expected}\"", JsonSerializer.Serialize<Measure>(read), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("interval")]
    [InlineData("extensive_ratio")]
    [InlineData("count")]
    [InlineData("absolute")]
    public void A_stored_definition_with_a_level_its_values_cannot_support_does_not_read(string levelName)
    {
        var json = OldDefinition(TestMeasures.SpeechClarityMeasure, "ordinal", levelName);

        var ex = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Measure>(json));

        Assert.Contains("is stronger than the values of the measure support", ex.Message, StringComparison.Ordinal);
    }

    // The 12 names a definition could carry before the levels were narrowed to five, and the
    // level each reads as.
    public static TheoryData<string, MeasurementLevel> OldLevelNames { get; } = new()
    {
        { "binary", MeasurementLevel.Nominal },
        { "nominal", MeasurementLevel.Nominal },
        { "graded_membership", MeasurementLevel.Ordinal },
        { "ordinal", MeasurementLevel.Ordinal },
        { "interval", MeasurementLevel.Interval },
        { "log_interval", MeasurementLevel.Ordinal },
        { "extensive_ratio", MeasurementLevel.Ratio },
        { "cyclic_ratio", MeasurementLevel.Nominal },
        { "derived_ratio", MeasurementLevel.Ratio },
        { "count", MeasurementLevel.Absolute },
        { "amount", MeasurementLevel.Ratio },
        { "absolute", MeasurementLevel.Absolute },
    };

    // A type other than a measure that carries a level, as an API request does.
    private sealed record LevelHolder(MeasurementLevel Level);

    // Writes the measure as today's definition, then gives it the level name an older one carried.
    private static string OldDefinition(Measure measure, string currentName, string oldName)
    {
        var json = JsonSerializer.Serialize(measure);
        var current = $"\"level\":\"{currentName}\"";

        Assert.Contains(current, json, StringComparison.Ordinal);

        return json.Replace(current, $"\"level\":\"{oldName}\"", StringComparison.Ordinal);
    }
}

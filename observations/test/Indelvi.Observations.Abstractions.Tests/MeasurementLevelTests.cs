// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic;
using Axiotypic.Values;

namespace Indelvi.Observations;

public class MeasurementLevelTests
{
    // Reads a retired name as well, which is how a measure reads its own level.
    private static readonly JsonSerializerOptions s_legacy = new()
    {
        Converters = { new LegacyMeasurementLevelJsonConverter() },
    };

    [Theory]
    [MemberData(nameof(Values))]
    public void SerializeDeserialize(MeasurementLevel value)
    {
        Assert.Equivalent(value, JsonSerializer.Deserialize<MeasurementLevel>(JsonSerializer.Serialize(value)), strict: true);
    }

    [Theory]
    [MemberData(nameof(WireNames))]
    public void Level_reads_from_and_writes_its_wire_name(string wireName, MeasurementLevel level)
    {
        var json = $"\"{wireName}\"";

        Assert.Equal(level, JsonSerializer.Deserialize<MeasurementLevel>(json));
        Assert.Equal(json, JsonSerializer.Serialize(level));
        Assert.Equal(level, JsonSerializer.Deserialize<MeasurementLevel>(json, s_legacy));
        Assert.Equal(json, JsonSerializer.Serialize(level, s_legacy));
    }

    [Fact]
    public void Every_level_has_a_tested_wire_name()
    {
        var tested = WireNames.Select(static row => row.Data.Item2).ToArray();

        Assert.Equal(MeasurementLevel.All.Count, tested.Length);
        Assert.All(MeasurementLevel.All, level => Assert.Contains(level, tested));
    }

    [Fact]
    public void LegacyConverterRejectsUninitializedLevelsAndKeys()
    {
        var dictionary = new Dictionary<MeasurementLevel, int> { [default] = 1 };
        _ = Assert.Throws<InvalidOperationException>(() => JsonSerializer.Serialize(default(MeasurementLevel), s_legacy));
        _ = Assert.Throws<InvalidOperationException>(() => JsonSerializer.Serialize(dictionary, s_legacy));
    }

    [Theory]
    [MemberData(nameof(RetiredNames))]
    public void The_legacy_converter_reads_a_retired_name_as_its_level_and_writes_that_level(
        string retiredName,
        MeasurementLevel level,
        string writtenName)
    {
        var read = JsonSerializer.Deserialize<MeasurementLevel>($"\"{retiredName}\"", s_legacy);

        Assert.Equal(level, read);
        Assert.Equal($"\"{writtenName}\"", JsonSerializer.Serialize(read, s_legacy));
        Assert.Equal($"\"{writtenName}\"", JsonSerializer.Serialize(read));
    }

    [Theory]
    [MemberData(nameof(RetiredNames))]
    public void A_retired_name_does_not_read_as_a_level_by_default(
        string retiredName,
        MeasurementLevel level,
        string writtenName)
    {
        _ = level;
        _ = writtenName;

        // Only a measure definition, or a property that opts in, reads a retired name.
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MeasurementLevel>($"\"{retiredName}\""));
        _ = Assert.Throws<JsonException>(
            () => JsonSerializer.Deserialize<Dictionary<MeasurementLevel, int>>($"{{\"{retiredName}\":1}}"));
    }

    [Theory]
    [MemberData(nameof(RetiredNames))]
    public void TryFromLegacyValue_gives_the_level_a_retired_name_reads_as(
        string retiredName,
        MeasurementLevel level,
        string writtenName)
    {
        Assert.True(MeasurementLevel.TryFromLegacyValue((AsciiString)retiredName, out var result));
        Assert.Equal(level, result);
        Assert.Equal(writtenName, result.ToString());
    }

    [Theory]
    [MemberData(nameof(RetiredNames))]
    public void A_retired_name_is_not_a_valid_value(string retiredName, MeasurementLevel level, string writtenName)
    {
        _ = level;
        _ = writtenName;

        Assert.False(MeasurementLevel.IsValidValue((AsciiString)retiredName));
        Assert.False(MeasurementLevel.TryFromValue((AsciiString)retiredName, out _));
        Assert.False(MeasurementLevel.TryParse(retiredName, out _));
    }

    [Fact]
    public void There_are_eight_retired_names()
    {
        Assert.Equal(8, RetiredNames.Count);
        Assert.Equal(8, RetiredNames.Select(static row => row.Data.Item1).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(WireNames))]
    public void TryFromLegacyValue_refuses_a_current_name(string wireName, MeasurementLevel level)
    {
        _ = level;

        Assert.False(MeasurementLevel.TryFromLegacyValue((AsciiString)wireName, out var result));
        Assert.Equal(default, result);
    }

    [Theory]
    [InlineData("frequency")]
    [InlineData("Nominal")]
    [InlineData("BINARY")]
    [InlineData("rat")]
    [InlineData("graded_membership_")]
    public void TryFromLegacyValue_refuses_an_unknown_name(string name)
    {
        Assert.False(MeasurementLevel.TryFromLegacyValue((AsciiString)name, out var result));
        Assert.Equal(default, result);
    }

    [Theory]
    [InlineData("\"frequency\"")]
    [InlineData("\"Nominal\"")]
    [InlineData("\"\"")]
    [InlineData("\"graded_membership_\"")]
    [InlineData("\"caf\\u00e9\"")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("true")]
    public void An_unknown_or_malformed_level_does_not_read(string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MeasurementLevel>(json));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MeasurementLevel>(json, s_legacy));
    }

    [Fact]
    public void A_name_too_long_to_be_a_level_does_not_read()
    {
        var json = $"\"{new string('n', 200)}\"";

        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MeasurementLevel>(json));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MeasurementLevel>(json, s_legacy));
    }

    [Fact]
    public void An_escaped_name_reads()
    {
        Assert.Equal(MeasurementLevel.Nominal, JsonSerializer.Deserialize<MeasurementLevel>("\"\\u006eominal\""));
        Assert.Equal(
            MeasurementLevel.Ordinal,
            JsonSerializer.Deserialize<MeasurementLevel>(
                "\"\\u0067\\u0072\\u0061\\u0064\\u0065\\u0064\\u005f\\u006d\\u0065\\u006d\\u0062\\u0065\\u0072"
                + "\\u0073\\u0068\\u0069\\u0070\"", s_legacy));
    }

    [Fact]
    public void A_level_reads_and_writes_as_a_property_name()
    {
        var read = JsonSerializer.Deserialize<Dictionary<MeasurementLevel, int>>("""{"ordinal":1,"ratio":2}""");

        Assert.NotNull(read);
        Assert.Equal(1, read[MeasurementLevel.Ordinal]);
        Assert.Equal(2, read[MeasurementLevel.Ratio]);
        Assert.Equal(/*lang=json,strict*/ """{"ordinal":1,"ratio":2}""", JsonSerializer.Serialize(read));
    }

    [Fact]
    public void The_legacy_converter_reads_a_retired_name_as_a_property_name()
    {
        var read = JsonSerializer.Deserialize<Dictionary<MeasurementLevel, int>>(
            """{"ordinal":1,"extensive_ratio":2}""",
            s_legacy);

        Assert.NotNull(read);
        Assert.Equal(1, read[MeasurementLevel.Ordinal]);
        Assert.Equal(2, read[MeasurementLevel.Ratio]);
        Assert.Equal(/*lang=json,strict*/ """{"ordinal":1,"ratio":2}""", JsonSerializer.Serialize(read, s_legacy));
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void Level_supports_what_its_scale_admits(
        MeasurementLevel level,
        bool supportsOrder,
        bool supportsDifferences,
        bool supportsRatios,
        bool hasFixedUnit)
    {
        Assert.Equal(supportsOrder, level.SupportsOrder);
        Assert.Equal(supportsDifferences, level.SupportsDifferences);
        Assert.Equal(supportsRatios, level.SupportsRatios);
        Assert.Equal(hasFixedUnit, level.HasFixedUnit);
    }

    [Fact]
    public void Only_an_interval_or_ratio_level_requires_a_unit()
    {
        Assert.False(MeasurementLevel.Nominal.RequiresUnit);
        Assert.False(MeasurementLevel.Ordinal.RequiresUnit);
        Assert.True(MeasurementLevel.Interval.RequiresUnit);
        Assert.True(MeasurementLevel.Ratio.RequiresUnit);
        Assert.False(MeasurementLevel.Absolute.RequiresUnit);
        Assert.False(default(MeasurementLevel).RequiresUnit);
    }

    [Fact]
    public void Every_level_has_a_tested_scale()
    {
        var tested = Scales.Select(static row => row.Data.Item1).ToArray();

        Assert.Equal(MeasurementLevel.All.Count, tested.Length);
        Assert.All(MeasurementLevel.All, level => Assert.Contains(level, tested));
    }

    [Fact]
    public void The_five_levels_are_ordered_weakest_first()
    {
        MeasurementLevel[] expected =
        [
            MeasurementLevel.Nominal,
            MeasurementLevel.Ordinal,
            MeasurementLevel.Interval,
            MeasurementLevel.Ratio,
            MeasurementLevel.Absolute,
        ];

        Assert.Equal(expected, MeasurementLevel.All);
        Assert.Equal(expected, expected.Reverse().Order());

        for (var i = 0; i < expected.Length; i++)
        {
            for (var j = 0; j < expected.Length; j++)
            {
                var left = expected[i];
                var right = expected[j];

                Assert.Equal(i.CompareTo(j), left.CompareTo(right));
                Assert.Equal(i < j, left < right);
                Assert.Equal(i <= j, left <= right);
                Assert.Equal(i > j, left > right);
                Assert.Equal(i >= j, left >= right);
                Assert.Equal(i <= j, left.IsNoStrongerThan(right));
            }
        }
    }

    [Fact]
    public void The_lookup_cannot_be_changed_by_a_caller()
    {
        Assert.Equal(MeasurementLevel.All.Count, MeasurementLevel.Lookup.Count);
        Assert.All(MeasurementLevel.All, level => Assert.Equal(level, MeasurementLevel.Lookup[(AsciiString)level.ToString()]));
        Assert.False(MeasurementLevel.Lookup is IDictionary<AsciiString, MeasurementLevel> { IsReadOnly: false });
        Assert.False(YesNoUnsure.Lookup is IDictionary<AsciiString, YesNoUnsure> { IsReadOnly: false });
    }

    [Fact]
    public void An_uninitialized_level_sorts_below_nominal_and_has_no_strength_to_compare()
    {
        var level = default(MeasurementLevel);

        Assert.True(level < MeasurementLevel.Nominal);
        Assert.Equal(0, level.CompareTo(default));
        Assert.All(MeasurementLevel.All, other => Assert.False(level.IsNoStrongerThan(other)));
        Assert.All(MeasurementLevel.All, other => Assert.False(other.IsNoStrongerThan(level)));
        Assert.False(level.IsNoStrongerThan(default));
    }

    [Theory]
    [MemberData(nameof(ValidPairs))]
    public void IsValidFor_accepts_a_level_the_value_type_supports(MeasureType measureType, MeasurementLevel level)
    {
        Assert.True(level.IsValidFor(measureType));
    }

    [Theory]
    [MemberData(nameof(InvalidPairs))]
    public void IsValidFor_rejects_a_level_stronger_than_the_value_type_supports(
        MeasureType measureType,
        MeasurementLevel level)
    {
        Assert.False(level.IsValidFor(measureType));
    }

    [Fact]
    public void IsValidFor_rejects_an_unknown_measure_type()
    {
        Assert.False(MeasurementLevel.Nominal.IsValidFor(MeasureType.Unknown));
        Assert.False(MeasurementLevel.Nominal.IsValidFor((MeasureType)(-1)));
    }

    [Fact]
    public void Every_level_is_valid_for_a_count()
    {
        // A count supports the strongest level, so it can declare any of the five.
        Assert.All(MeasurementLevel.All, level => Assert.True(level.IsValidFor(MeasurementValueType.Count)));
        Assert.All(MeasurementLevel.All, level => Assert.True(level.IsValidFor(MeasureType.Count)));
    }

    [Theory]
    [MemberData(nameof(StrongestLevels))]
    public void IsValidFor_accepts_the_strongest_level_a_value_type_supports(
        MeasurementValueType valueType,
        MeasurementLevel level)
    {
        Assert.True(level.IsValidFor(valueType));
        Assert.All(
            MeasurementLevel.All,
            other => Assert.Equal(other <= level, other.IsValidFor(valueType)));
    }

    [Fact]
    public void Every_value_type_has_a_tested_strongest_level()
    {
        var valueTypes = Enum.GetValues<MeasurementValueType>();
        var tested = StrongestLevels.Select(static row => row.Data.Item1).ToArray();

        // Throws for a value type that has no strongest level.
        Assert.All(valueTypes, valueType => Assert.True(MeasurementLevel.Nominal.IsValidFor(valueType)));
        Assert.All(valueTypes, valueType => Assert.Contains(valueType, tested));
    }

    [Theory]
    [MemberData(nameof(ObservationValues))]
    public void An_observation_value_declares_its_strongest_level(string name, MeasurementLevel strongest)
    {
        var value = s_observationValues[name];

        Assert.Equal(strongest, value.StrongestLevel);

        // A type may support less than its kind does, and never more.
        Assert.True(value.StrongestLevel.IsValidFor(value.ValueType));
    }

    [Fact]
    public void Every_value_type_has_an_observation_value_with_a_tested_strongest_level()
    {
        var tested = s_observationValues.Values.Select(static value => value.ValueType).Distinct();

        Assert.Equal(Enum.GetValues<MeasurementValueType>().Order(), tested.Order());
        Assert.Equal(s_observationValues.Count, ObservationValues.Count);
    }

    [Fact]
    public void Every_observation_value_type_in_the_assembly_has_a_tested_strongest_level()
    {
        var declared = typeof(IObservationValue).Assembly.GetTypes()
            .Where(static type => type.IsValueType && typeof(IObservationValue).IsAssignableFrom(type))
            .Select(static type => type.Name)
            .Order();

        Assert.Equal(declared, s_observationValues.Keys.Order());
    }

    [Fact]
    public void IsValidFor_throws_for_an_undefined_value_type()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(
            () => MeasurementLevel.Ordinal.IsValidFor((MeasurementValueType)(-1)));
    }

    [Fact]
    public void An_uninitialized_level_supports_nothing_and_is_valid_for_no_type()
    {
        var level = default(MeasurementLevel);

        Assert.False(level.SupportsOrder);
        Assert.False(level.SupportsDifferences);
        Assert.False(level.SupportsRatios);
        Assert.False(level.HasFixedUnit);
        Assert.False(level.IsValidFor(MeasureType.Binary));
        Assert.All(Enum.GetValues<MeasurementValueType>(), valueType => Assert.False(level.IsValidFor(valueType)));
    }

    public static TheoryData<MeasurementLevel> Values { get; } = [.. MeasurementLevel.All];

    // The strings stored in measure definitions. They are literals so that a renamed level fails
    // here even though it still round-trips.
    public static TheoryData<string, MeasurementLevel> WireNames { get; } = new()
    {
        { "nominal", MeasurementLevel.Nominal },
        { "ordinal", MeasurementLevel.Ordinal },
        { "interval", MeasurementLevel.Interval },
        { "ratio", MeasurementLevel.Ratio },
        { "absolute", MeasurementLevel.Absolute },
    };

    // The eight names retired when the levels were narrowed to five: the name, the level it reads
    // as and the name that level is written with. Older definitions still carry them.
    public static TheoryData<string, MeasurementLevel, string> RetiredNames { get; } = new()
    {
        { "binary", MeasurementLevel.Nominal, "nominal" },
        { "graded_membership", MeasurementLevel.Ordinal, "ordinal" },
        { "log_interval", MeasurementLevel.Ordinal, "ordinal" },
        { "extensive_ratio", MeasurementLevel.Ratio, "ratio" },
        { "cyclic_ratio", MeasurementLevel.Nominal, "nominal" },
        { "derived_ratio", MeasurementLevel.Ratio, "ratio" },
        { "count", MeasurementLevel.Absolute, "absolute" },
        { "amount", MeasurementLevel.Ratio, "ratio" },
    };

    // Level, then: order, differences, ratios, fixed unit.
    public static TheoryData<MeasurementLevel, bool, bool, bool, bool> Scales { get; } = new()
    {
        { MeasurementLevel.Nominal, false, false, false, false },
        { MeasurementLevel.Ordinal, true, false, false, false },
        { MeasurementLevel.Interval, true, true, false, false },
        { MeasurementLevel.Ratio, true, true, true, false },
        { MeasurementLevel.Absolute, true, true, true, true },
    };

    public static TheoryData<MeasurementValueType, MeasurementLevel> StrongestLevels { get; } = new()
    {
        { MeasurementValueType.Binary, MeasurementLevel.Ordinal },
        { MeasurementValueType.Category, MeasurementLevel.Ordinal },
        { MeasurementValueType.Amount, MeasurementLevel.Ratio },
        { MeasurementValueType.Count, MeasurementLevel.Absolute },
        { MeasurementValueType.SignedRatio, MeasurementLevel.Absolute },
        { MeasurementValueType.Proportion, MeasurementLevel.Absolute },
    };

    public static TheoryData<MeasureType, MeasurementLevel> ValidPairs { get; } = new()
    {
        // One answer can mean more than the other, so a binary measure can be ordinal.
        { MeasureType.Binary, MeasurementLevel.Nominal },
        { MeasureType.Binary, MeasurementLevel.Ordinal },
        { MeasureType.BinaryChecklistItem, MeasurementLevel.Ordinal },

        // A weaker level than the values support is valid.
        { MeasureType.SpeechClarity, MeasurementLevel.Nominal },
        { MeasureType.SpeechClarity, MeasurementLevel.Ordinal },
        { MeasureType.BehaviorFrequencyWord, MeasurementLevel.Ordinal },
        { MeasureType.CompletenessSentence, MeasurementLevel.Ordinal },
        { MeasureType.Amount, MeasurementLevel.Ordinal },
        { MeasureType.Amount, MeasurementLevel.Interval },
        { MeasureType.Amount, MeasurementLevel.Ratio },
        { MeasureType.Count, MeasurementLevel.Ordinal },
        { MeasureType.Count, MeasurementLevel.Ratio },
        { MeasureType.Count, MeasurementLevel.Absolute },
    };

    public static TheoryData<MeasureType, MeasurementLevel> InvalidPairs { get; } = new()
    {
        { MeasureType.Binary, MeasurementLevel.Interval },
        { MeasureType.BinarySpeechSound, MeasurementLevel.Ratio },
        { MeasureType.Binary, MeasurementLevel.Absolute },
        { MeasureType.SpeechClarity, MeasurementLevel.Interval },
        { MeasureType.SpeechClarityChecklistItem, MeasurementLevel.Ratio },
        { MeasureType.BehaviorFrequency, MeasurementLevel.Interval },
        { MeasureType.Completeness, MeasurementLevel.Absolute },

        // An amount has a unit, so it is not absolute.
        { MeasureType.Amount, MeasurementLevel.Absolute },
    };

    // One value of each type that implements IObservationValue, keyed by the type's name.
    private static readonly Dictionary<string, IObservationValue> s_observationValues = new()
    {
        [nameof(Binary)] = Binary.True,
        [nameof(YesNo)] = YesNo.Yes,
        [nameof(BehaviorFrequency)] = BehaviorFrequency.Developing,
        [nameof(SpeechClarity)] = SpeechClarity.Developing,
        [nameof(Completeness)] = Completeness.Developing,
        [nameof(Count)] = new Count(3u),
        [nameof(Amount)] = new Amount(1.5m),
        [nameof(SignedRatio)] = new SignedRatio(-0.5m),
        [nameof(Proportion)] = new Proportion(0.5m),
    };

    public static TheoryData<string, MeasurementLevel> ObservationValues { get; } = new()
    {
        { nameof(Binary), MeasurementLevel.Ordinal },
        { nameof(YesNo), MeasurementLevel.Ordinal },
        { nameof(BehaviorFrequency), MeasurementLevel.Ordinal },
        { nameof(SpeechClarity), MeasurementLevel.Ordinal },
        { nameof(Completeness), MeasurementLevel.Ordinal },
        { nameof(Count), MeasurementLevel.Absolute },
        { nameof(Amount), MeasurementLevel.Ratio },
        { nameof(SignedRatio), MeasurementLevel.Absolute },
        { nameof(Proportion), MeasurementLevel.Absolute },
    };
}

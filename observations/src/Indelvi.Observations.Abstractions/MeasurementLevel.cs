// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.Frozen;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Hashing;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// Identifies the level of measurement (or scale of measure) used by a measure.
/// </summary>
/// <remarks>
/// <para>
/// The five levels are ordered from <see cref="Nominal"/>, the weakest, to <see cref="Absolute"/>,
/// the strongest. Each level admits what the weaker ones admit, so a level compares as less than
/// a stronger one.
/// </para>
/// <para>
/// A level says what may be done with a value. It does not say which values can occur, which is
/// the job of <see cref="MeasurementValueType"/>.
/// </para>
/// <para>
/// A level reads from and writes to JSON as one of its five names, and no other name reads. A
/// measure definition written before the levels were narrowed to five may carry one of eight
/// retired names. <see cref="LegacyMeasurementLevelJsonConverter"/> reads those too, each as the
/// level <see cref="TryFromLegacyValue"/> gives, and a measure applies it to its own level. Any
/// other type that must read a retired name applies that converter to its property.
/// </para>
/// </remarks>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[JsonConverter(typeof(JsonUtf8SpanSerializableValueConverter<MeasurementLevel, AsciiString>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct MeasurementLevel
    : IEquatableValue<MeasurementLevel, AsciiString>,
      IEnumeratedValue<MeasurementLevel>,
      IUtf8SpanSerializable<MeasurementLevel>,
      IRepeatableHash64,
      IComparable<MeasurementLevel>
{
    // The longest name that reads as a level: the retired "graded_membership".
    internal const int MaxLegacyValueLength = 17;

    /// <summary>
    /// Gets the maximum length, in characters, of the serialized representation of a <see cref="MeasurementLevel"/>.
    /// </summary>
    public static int MaxSerializedCharLength => 32;

    /// <summary>Gets whether this value is initialized and can be serialized.</summary>
    public bool IsInitialized => !_value.IsEmpty;

    /// <summary>Returns the value's text, or <c>&lt;uninitialized&gt;</c> for diagnostics if this is the default.</summary>
    public override string ToString()
    {
        return IsInitialized ? ToString(null, null) : "<uninitialized>";
    }

    /// <summary>
    /// Gets the maximum length, in bytes, of the serialized representation of a <see cref="MeasurementLevel"/>.
    /// </summary>
    public static int MaxSerializedByteLength => MaxSerializedCharLength;

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="MeasurementLevel"/> value.
    /// </summary>
    /// <remarks>
    /// A retired name is not a valid value, so it does not parse and does not read from JSON. See
    /// <see cref="TryFromLegacyValue"/> and <see cref="LegacyMeasurementLevelJsonConverter"/>.
    /// </remarks>
    public static bool IsValidValue(AsciiString value)
    {
        return value.Length is >= 5 and <= 8 && Lookup.ContainsKey(value);
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }

    /// <summary>
    /// Values name categories that have no order, such as a blood type. A value keeps its meaning
    /// under any relabeling. Equality is meaningful, so counts, proportions and the mode apply.
    /// </summary>
    public static readonly MeasurementLevel Nominal = new((AsciiString)"nominal", true);

    /// <summary>
    /// Values have an order, but the differences between them are not equal, such as a Likert
    /// rating. A value keeps its meaning under any increasing function. A median and percentiles
    /// by rank apply.
    /// </summary>
    public static readonly MeasurementLevel Ordinal = new((AsciiString)"ordinal", true);

    /// <summary>
    /// Values are numbers whose differences are meaningful and whose zero is arbitrary, such as a
    /// temperature in degrees Celsius. A value keeps its meaning under a change of unit and
    /// origin. A mean and a standard deviation apply.
    /// </summary>
    public static readonly MeasurementLevel Interval = new((AsciiString)"interval", true);

    /// <summary>
    /// Values are numbers whose zero means none of what is measured, such as a weight or an age.
    /// A value keeps its meaning under a change of unit. Ratios of values are meaningful.
    /// </summary>
    public static readonly MeasurementLevel Ratio = new((AsciiString)"ratio", true);

    /// <summary>
    /// Values are numbers whose unit is fixed as well as their zero, such as a count or a
    /// probability. A value needs no unit to be understood.
    /// </summary>
    public static readonly MeasurementLevel Absolute = new((AsciiString)"absolute", true);

    /// <summary>
    /// Gets all defined <see cref="MeasurementLevel"/> values, weakest first.
    /// </summary>
    public static IReadOnlyCollection<MeasurementLevel> All { get; } =
    [
        Nominal,
        Ordinal,
        Interval,
        Ratio,
        Absolute
    ];

    /// <summary>
    /// A lookup of all defined <see cref="MeasurementLevel"/> values keyed by their underlying value.
    /// </summary>
    public static readonly IReadOnlyDictionary<AsciiString, MeasurementLevel> Lookup = All.ToFrozenDictionary(r => r._value);

    // The eight names retired when the levels were narrowed to five, and the level each reads
    // as. Where two levels could apply the name reads as the weaker one, which admits nothing
    // false.
    private static readonly Dictionary<AsciiString, MeasurementLevel> s_legacyLookup = new()
    {
        // Two outcomes are categories. One of them need not mean more than the other.
        [(AsciiString)"binary"] = Nominal,

        // The degree of membership is ordered although the categories are not.
        [(AsciiString)"graded_membership"] = Ordinal,

        // Its rescaling keeps the order of values and not their differences.
        [(AsciiString)"log_interval"] = Ordinal,

        [(AsciiString)"extensive_ratio"] = Ratio,

        // Neither an order nor an ordinary mean holds around a cycle.
        [(AsciiString)"cyclic_ratio"] = Nominal,

        [(AsciiString)"derived_ratio"] = Ratio,
        [(AsciiString)"count"] = Absolute,
        [(AsciiString)"amount"] = Ratio,
    };

    // The position of each level among the five, weakest first.
    private const int NominalRank = 0;
    private const int OrdinalRank = 1;
    private const int IntervalRank = 2;
    private const int RatioRank = 3;
    private const int AbsoluteRank = 4;

    // An uninitialized level has no place among the five. It sorts below nominal, so it supports
    // nothing.
    private const int NoRank = -1;

    /// <summary>
    /// Gets the level that a name retired when the levels were narrowed to five reads as.
    /// </summary>
    /// <param name="value">The retired name, as an older definition or request carries it.</param>
    /// <param name="result">When this method returns <see langword="true"/>, the level that
    /// <paramref name="value"/> reads as; otherwise, the default value.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="value"/> is one of the eight retired names;
    /// otherwise <see langword="false"/>, including when it is one of the five current names.
    /// </returns>
    /// <remarks>
    /// <para>
    /// <c>binary</c> and <c>cyclic_ratio</c> read as <see cref="Nominal"/>.
    /// <c>graded_membership</c> and <c>log_interval</c> read as <see cref="Ordinal"/>.
    /// <c>extensive_ratio</c>, <c>derived_ratio</c> and <c>amount</c> read as <see cref="Ratio"/>.
    /// <c>count</c> reads as <see cref="Absolute"/>.
    /// </para>
    /// <para>
    /// Where two levels could apply the name reads as the weaker one, which admits nothing false.
    /// An author may then declare the stronger level.
    /// </para>
    /// </remarks>
    public static bool TryFromLegacyValue(AsciiString value, out MeasurementLevel result)
    {
        if (value.Length is >= 5 and <= MaxLegacyValueLength)
        {
            return s_legacyLookup.TryGetValue(value, out result);
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Gets a value indicating whether values measured at this level have a meaningful order, so
    /// that a median or a percentile by rank applies.
    /// </summary>
    /// <remarks>An uninitialized level supports nothing.</remarks>
    public bool SupportsOrder => Rank >= OrdinalRank;

    /// <summary>
    /// Gets a value indicating whether the difference between two values measured at this level
    /// is meaningful, so that a mean or a standard deviation applies.
    /// </summary>
    /// <remarks>An uninitialized level supports nothing.</remarks>
    public bool SupportsDifferences => Rank >= IntervalRank;

    /// <summary>
    /// Gets a value indicating whether the ratio of two values measured at this level is
    /// meaningful, because zero means none of what is measured.
    /// </summary>
    /// <remarks>An uninitialized level supports nothing.</remarks>
    public bool SupportsRatios => Rank >= RatioRank;

    /// <summary>
    /// Gets a value indicating whether the unit of this level is fixed, so that a value needs no
    /// unit to be understood.
    /// </summary>
    /// <remarks>An uninitialized level supports nothing.</remarks>
    public bool HasFixedUnit => Rank == AbsoluteRank;

    /// <summary>
    /// Gets a value indicating whether a measure at this level must state the unit of its
    /// values, because the level leaves the unit open.
    /// </summary>
    /// <value>
    /// <see langword="true"/> for <see cref="Interval"/> and <see cref="Ratio"/>; otherwise,
    /// <see langword="false"/>. Below interval a difference means nothing, and at
    /// <see cref="Absolute"/> the unit is fixed, so a measure at those levels states no unit.
    /// </value>
    /// <remarks>
    /// Check this before a definition is stored. A new measure at such a level is refused
    /// without a unit, and a measure at any other level is refused with one.
    /// </remarks>
    public bool RequiresUnit => Rank is IntervalRank or RatioRank;

    /// <summary>
    /// Determines whether a measure of the specified type can declare this level.
    /// </summary>
    /// <param name="measureType">The measure type.</param>
    /// <returns>
    /// <see langword="true"/> if this level is no stronger than the values of
    /// <paramref name="measureType"/> support; otherwise <see langword="false"/>, including when
    /// <paramref name="measureType"/> is <see cref="MeasureType.Unknown"/> or is not defined.
    /// </returns>
    /// <remarks>See <see cref="IsValidFor(MeasurementValueType)"/> for what is compared.</remarks>
    public bool IsValidFor(MeasureType measureType)
    {
        return measureType.TryGetValueType(out var valueType) && IsValidFor(valueType);
    }

    /// <summary>
    /// Determines whether a measure whose observations carry the specified type of value can
    /// declare this level.
    /// </summary>
    /// <param name="valueType">The type of value observed.</param>
    /// <returns>
    /// <see langword="true"/> if this level is no stronger than <paramref name="valueType"/>
    /// supports; otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// A level weaker than the value type supports is valid: a count can be treated as ordinal. A
    /// stronger one is not: a category cannot be declared interval.
    /// </para>
    /// <para>
    /// This compares against the strongest level that any value of the kind supports. A value
    /// type may support less, as its <see cref="IObservationValue.StrongestLevel"/> says.
    /// </para>
    /// <para>
    /// An uninitialized level is not valid for any value type.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="valueType"/> is not a defined
    /// <see cref="MeasurementValueType"/>.</exception>
    public bool IsValidFor(MeasurementValueType valueType)
    {
        return IsNoStrongerThan(GetStrongestLevel(valueType));
    }

    /// <summary>
    /// Determines whether this level is one of the five and admits nothing that the specified
    /// level does not.
    /// </summary>
    /// <param name="strongest">The strongest level that the values support.</param>
    /// <returns>
    /// <see langword="true"/> if this level is initialized and is <paramref name="strongest"/> or
    /// a weaker level; otherwise, <see langword="false"/>.
    /// </returns>
    public bool IsNoStrongerThan(MeasurementLevel strongest)
    {
        var rank = Rank;
        return rank != NoRank && rank <= strongest.Rank;
    }

    /// <summary>
    /// Compares this level with another by strength.
    /// </summary>
    /// <param name="other">The level to compare with.</param>
    /// <returns>
    /// A negative value if this level is weaker than <paramref name="other"/>, zero if they are
    /// the same level and a positive value if it is stronger. An uninitialized level sorts below
    /// <see cref="Nominal"/>.
    /// </returns>
    /// <remarks>
    /// The comparison and its operators order levels and do not validate them: an uninitialized
    /// level compares as weaker than every level. To check the level a measure declares, use
    /// <see cref="IsNoStrongerThan"/> or <see cref="IsValidFor(MeasureType)"/>, which reject it.
    /// </remarks>
    public int CompareTo(MeasurementLevel other)
    {
        return Rank.CompareTo(other.Rank);
    }

    /// <summary>
    /// Determines whether one level is weaker than another.
    /// </summary>
    /// <remarks>See <see cref="CompareTo"/>. An uninitialized level is weaker than every level.</remarks>
    public static bool operator <(MeasurementLevel left, MeasurementLevel right)
    {
        return left.CompareTo(right) < 0;
    }

    /// <summary>
    /// Determines whether one level is weaker than or the same as another.
    /// </summary>
    /// <remarks>
    /// See <see cref="CompareTo"/>. An uninitialized level is weaker than every level, so this
    /// does not check that <paramref name="left"/> is a level a measure can declare.
    /// </remarks>
    public static bool operator <=(MeasurementLevel left, MeasurementLevel right)
    {
        return left.CompareTo(right) <= 0;
    }

    /// <summary>
    /// Determines whether one level is stronger than another.
    /// </summary>
    /// <remarks>See <see cref="CompareTo"/>.</remarks>
    public static bool operator >(MeasurementLevel left, MeasurementLevel right)
    {
        return left.CompareTo(right) > 0;
    }

    /// <summary>
    /// Determines whether one level is stronger than or the same as another.
    /// </summary>
    /// <remarks>See <see cref="CompareTo"/>.</remarks>
    public static bool operator >=(MeasurementLevel left, MeasurementLevel right)
    {
        return left.CompareTo(right) >= 0;
    }

    // The position of this level among the five, or NoRank when the level is uninitialized.
    private int Rank
    {
        get
        {
            if (this == Nominal)
            {
                return NominalRank;
            }

            if (this == Ordinal)
            {
                return OrdinalRank;
            }

            if (this == Interval)
            {
                return IntervalRank;
            }

            if (this == Ratio)
            {
                return RatioRank;
            }

            if (this == Absolute)
            {
                return AbsoluteRank;
            }

            return NoRank;
        }
    }

    // The strongest level that any value of the kind supports.
    private static MeasurementLevel GetStrongestLevel(MeasurementValueType valueType)
    {
        switch (valueType)
        {
            case MeasurementValueType.Binary:
                // One answer can mean more than the other, as in "can sit unsupported".
                return Ordinal;
            case MeasurementValueType.Category:
                // The level says whether the codes are ordered. Their differences never are.
                return Ordinal;
            case MeasurementValueType.Amount:
                return Ratio;
            case MeasurementValueType.Count:
                return Absolute;
            case MeasurementValueType.SignedRatio:
            case MeasurementValueType.Proportion:
                // Both are bounded by one, so the unit is fixed.
                return Absolute;
            default:
                ThrowHelper.ThrowArgumentOutOfRangeException(nameof(valueType));
                return default; // unreachable
        }
    }
}

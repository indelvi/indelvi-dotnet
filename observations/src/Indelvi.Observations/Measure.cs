// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// A measure represents a statement about a subject that is assigned a value by an observation.
/// </summary>
/// <remarks>
/// <para>
/// A measure declares a measurement level no stronger than its values support. At the interval
/// and ratio levels it states a unit, and at no other level. Only a ratio or an absolute measure
/// can be extensive. A constructor throws <see cref="ArgumentException"/> for a definition that
/// breaks one of these rules. Deserializing one from JSON throws <see cref="JsonException"/>.
/// </para>
/// <para>
/// A definition written before the levels were narrowed to five may carry a retired level name.
/// It still reads, as the level <see cref="MeasurementLevel.TryFromLegacyValue"/> gives, and is
/// written back with one of the five names.
/// </para>
/// <para>
/// To check a definition before it is stored, use <see cref="MeasurementLevel.IsValidFor(MeasureType)"/>,
/// <see cref="MeasurementLevel.RequiresUnit"/>, <see cref="MeasurementLevel.SupportsRatios"/> and
/// <see cref="IsValidUnit"/>.
/// </para>
/// <para>
/// A measure reads and writes as JSON with its <see cref="MeasureType"/> as the discriminator,
/// <c>type</c>. The shapes without a parameter are declared here. A shape with a parameter reads and
/// writes once an <see cref="ObservationShapeRegistry"/> that includes it modifies the JSON type info.
/// </para>
/// <para>
/// To keep a stored identifier, use <see cref="Measure{TValue}.FromStoredDefinition"/> or
/// <see cref="Measure{TValue,TParam}.FromStoredDefinition"/>. Both accept older definitions that lack
/// a unit. New measures derive their identifier from the URI and require a unit at interval and ratio levels.
/// </para>
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(Measure<Binary>), (int)MeasureType.Binary)]
[JsonDerivedType(typeof(Measure<BehaviorFrequency>), (int)MeasureType.BehaviorFrequency)]
[JsonDerivedType(typeof(Measure<Count>), (int)MeasureType.Count)]
[JsonDerivedType(typeof(Measure<Amount>), (int)MeasureType.Amount)]
[JsonDerivedType(typeof(Measure<SpeechClarity>), (int)MeasureType.SpeechClarity)]
[JsonDerivedType(typeof(Measure<Completeness>), (int)MeasureType.Completeness)]
public abstract class Measure : IMeasure, IEquatable<Measure>
{
    /// <summary>
    /// Gets the maximum number of printable ASCII characters in a <see cref="Unit"/>.
    /// </summary>
    public static int MaxUnitLength => 64;

    /// <summary>
    /// Initializes a new <see cref="Measure"/> with an identifier derived from <paramref name="uri"/>.
    /// </summary>
    /// <param name="uri">A URI that uniquely identifies the measure.</param>
    /// <param name="measurementLevel">The measurement level of the values produced by this measure.</param>
    /// <param name="strongestLevel">The strongest measurement level that the values of this measure support.</param>
    /// <param name="name">A short human-readable name for the measure.</param>
    /// <param name="statement">The statement assigned a value by an observation of this measure.</param>
    /// <param name="sequence">The order in which the measure should be displayed.</param>
    /// <param name="unit">The unit of the values, required when <paramref name="measurementLevel"/> is
    /// interval or ratio and not permitted otherwise.</param>
    /// <param name="isExtensive">Whether values add across disjoint parts.</param>
    /// <exception cref="ArgumentException">The level, the unit or <paramref name="isExtensive"/> is
    /// not valid for the measure, or <paramref name="unit"/> is missing at an interval or ratio level.</exception>
    protected Measure(
        Uri uri,
        MeasurementLevel measurementLevel,
        MeasurementLevel strongestLevel,
        string name,
        string statement,
        uint sequence,
        string? unit,
        bool isExtensive)
        : this(
            DeriveId(uri),
            uri,
            measurementLevel,
            strongestLevel,
            name,
            statement,
            sequence,
            unit,
            isExtensive)
    {
        if (unit is null && measurementLevel.RequiresUnit)
        {
            throw new ArgumentException(
                $"A measure at the '{measurementLevel}' level needs a unit.",
                nameof(unit));
        }
    }

    /// <summary>
    /// Initializes a new <see cref="Measure"/> with an explicit identifier.
    /// </summary>
    /// <param name="id">The identifier for the measure.</param>
    /// <param name="uri">A URI that uniquely identifies the measure.</param>
    /// <param name="measurementLevel">The measurement level of the values produced by this measure.</param>
    /// <param name="strongestLevel">The strongest measurement level that the values of this measure support.</param>
    /// <param name="name">A short human-readable name for the measure.</param>
    /// <param name="statement">The statement assigned a value by an observation of this measure.</param>
    /// <param name="sequence">The order in which the measure should be displayed.</param>
    /// <param name="unit">The unit of the values. It is permitted only when
    /// <paramref name="measurementLevel"/> is interval or ratio. It may be <see langword="null"/>
    /// there, so that a definition written before measures carried a unit still reads.</param>
    /// <param name="isExtensive">Whether values add across disjoint parts.</param>
    /// <exception cref="ArgumentException">The identifier, level, unit or <paramref name="isExtensive"/> is
    /// not valid for the measure.</exception>
    protected Measure(
        MeasureId id,
        Uri uri,
        MeasurementLevel measurementLevel,
        MeasurementLevel strongestLevel,
        string name,
        string statement,
        uint sequence,
        string? unit,
        bool isExtensive)
        : this(
            id,
            uri,
            measurementLevel,
            strongestLevel,
            name,
            statement,
            sequence,
            unit,
            isExtensive,
            fromJson: false)
    {
    }

    /// <summary>
    /// Initializes a new <see cref="Measure"/>. An invalid definition throws <see cref="JsonException"/> when
    /// <paramref name="fromJson"/> is <see langword="true"/>, because a web application reports any other
    /// exception from a request body as a server error. Otherwise it throws <see cref="ArgumentException"/>.
    /// </summary>
    private protected Measure(
        MeasureId id,
        Uri uri,
        MeasurementLevel measurementLevel,
        MeasurementLevel strongestLevel,
        string name,
        string statement,
        uint sequence,
        string? unit,
        bool isExtensive,
        bool fromJson)
    {
        if (!MeasureId.IsValidValue(id.ToUInt64()))
        {
            throw Invalid("A measure needs a valid identifier.", nameof(id));
        }

        if (!fromJson)
        {
            ArgumentNullException.ThrowIfNull(uri);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentException.ThrowIfNullOrWhiteSpace(statement);
        }
        else if (uri is null || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(statement))
        {
            throw new JsonException("A measure needs a 'uri', a 'name' and a 'statement'.");
        }

        if (!measurementLevel.IsNoStrongerThan(strongestLevel))
        {
            throw Invalid(
                measurementLevel == default
                    ? "A measure needs a measurement level."
                    : $"The '{measurementLevel}' level is stronger than the values of the measure support. "
                        + $"The strongest level they support is '{strongestLevel}'.",
                nameof(measurementLevel));
        }

        if (unit is not null)
        {
            if (!measurementLevel.RequiresUnit)
            {
                throw Invalid(
                    $"A measure at the '{measurementLevel}' level has no unit. "
                        + "Only an interval or a ratio measure states one.",
                    nameof(unit));
            }

            if (!IsValidUnit(unit))
            {
                throw Invalid(
                    $"A unit is 1 to {MaxUnitLength} printable ASCII characters with no spaces.",
                    nameof(unit));
            }
        }

        if (isExtensive && !measurementLevel.SupportsRatios)
        {
            throw Invalid(
                $"A measure at the '{measurementLevel}' level cannot be extensive. "
                    + "Only ratio and absolute values add.",
                nameof(isExtensive));
        }

        Id = id;
        Uri = uri;
        MeasurementLevel = measurementLevel;
        Name = name;
        Statement = statement;
        Sequence = sequence;
        Unit = unit;
        IsExtensive = isExtensive;

        Exception Invalid(string message, string parameter)
        {
            return fromJson ? new JsonException(message) : new ArgumentException(message, parameter);
        }
    }

    private static MeasureId DeriveId(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return MeasureId.FromUri(uri);
    }

    /// <inheritdoc/>
    [JsonPropertyName("id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public MeasureId Id { get; }

    /// <inheritdoc/>
    [JsonPropertyName("uri")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public Uri Uri { get; }

    /// <inheritdoc/>
    [JsonPropertyName("level")]
    [JsonConverter(typeof(LegacyMeasurementLevelJsonConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public MeasurementLevel MeasurementLevel { get; }

    /// <inheritdoc/>
    [JsonPropertyName("name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string Name { get; }

    /// <inheritdoc/>
    [JsonPropertyName("statement")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string Statement { get; }

    /// <inheritdoc/>
    [JsonPropertyName("sequence")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public uint Sequence { get; }

    /// <inheritdoc/>
    [JsonPropertyName("unit")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Unit { get; }

    /// <inheritdoc/>
    [JsonPropertyName("extensive")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsExtensive { get; }

    /// <summary>
    /// Determines whether the specified value can be the <see cref="Unit"/> of a measure.
    /// </summary>
    /// <param name="unit">The unit to check.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="unit"/> is 1 to <see cref="MaxUnitLength"/>
    /// printable ASCII characters with no spaces, which every UCUM code is; otherwise,
    /// <see langword="false"/>.
    /// </returns>
    /// <remarks>This checks the characters only. It does not check that UCUM defines the code.</remarks>
    public static bool IsValidUnit([NotNullWhen(true)] string? unit)
    {
        if (string.IsNullOrEmpty(unit) || unit.Length > MaxUnitLength)
        {
            return false;
        }

        foreach (var c in unit)
        {
            if (c is <= (char)0x20 or >= (char)0x7F)
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return HashCode.Combine(Id);
    }

    /// <summary>
    /// Returns whether the other measure has the same <see cref="Id"/>. This does not compare anything else.
    /// </summary>
    public bool Equals(Measure? other)
    {
        return other is not null && Id == other.Id;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return Equals(obj as Measure);
    }
}

/// <summary>
/// A measure that produces observations carrying a single value of type <typeparamref name="TValue"/>.
/// </summary>
/// <typeparam name="TValue">The type of value assigned by an observation.</typeparam>
/// <remarks>
/// The supported values are <see cref="Binary"/>, <see cref="BehaviorFrequency"/>, <see cref="Count"/>,
/// <see cref="Amount"/>, <see cref="SpeechClarity"/> and <see cref="Completeness"/>.
/// Use <see cref="IMeasureValue"/> as the value constraint in generic recording code.
/// Check <see cref="ObservationShapeRegistry.TryGetShape{TValue}"/> on <see cref="ObservationShapeRegistry.Default"/>
/// to find the corresponding discriminator before creating a measure.
/// </remarks>
public sealed class Measure<TValue> : Measure, IMeasure<TValue>
    where TValue : struct, IEquatable<TValue>, IMeasureValue
{
    /// <summary>
    /// Initializes a new <see cref="Measure{TValue}"/> with an identifier derived from <paramref name="uri"/>.
    /// </summary>
    /// <param name="uri">A URI that uniquely identifies the measure.</param>
    /// <param name="measurementLevel">The measurement level of the values produced by this measure.</param>
    /// <param name="name">A short human-readable name for the measure.</param>
    /// <param name="statement">The statement assigned a value by an observation of this measure.</param>
    /// <param name="sequence">The order in which the measure should be displayed.</param>
    /// <param name="unit">The unit of the values as a UCUM code, such as <c>min</c>. It is required
    /// when <paramref name="measurementLevel"/> is interval or ratio and not permitted otherwise.</param>
    /// <param name="isExtensive">Whether values add across disjoint parts, as words said do. It is
    /// permitted only when <paramref name="measurementLevel"/> is ratio or absolute.</param>
    /// <exception cref="NotSupportedException">No named <see cref="MeasureType"/> carries
    /// <typeparamref name="TValue"/> values.</exception>
    /// <exception cref="ArgumentException"><paramref name="measurementLevel"/> is uninitialized or is
    /// stronger than <typeparamref name="TValue"/> supports, or <paramref name="unit"/> or
    /// <paramref name="isExtensive"/> is not valid at that level.</exception>
    public Measure(
        Uri uri,
        MeasurementLevel measurementLevel,
        string name,
        string statement,
        uint sequence = default,
        string? unit = null,
        bool isExtensive = false)
        : base(uri, measurementLevel, SupportedStrongestLevel(), name, statement, sequence, unit, isExtensive)
    {
    }

    private Measure(
        MeasureId id,
        Uri uri,
        MeasurementLevel measurementLevel,
        string name,
        string statement,
        uint sequence,
        string? unit,
        bool isExtensive)
        : base(
            id,
            uri,
            measurementLevel,
            SupportedStrongestLevel(),
            name,
            statement,
            sequence,
            unit,
            isExtensive)
    {
    }

    [JsonConstructor]
#pragma warning disable CS0628 // External JSON source generators see private protected constructors in reference assemblies.
    private protected Measure(
#pragma warning restore CS0628
        Uri uri,
        MeasureId id,
        MeasurementLevel measurementLevel,
        string name,
        string statement,
        uint sequence,
        string? unit = null,
        bool isExtensive = false)
        : base(
            id,
            uri,
            measurementLevel,
            SupportedStrongestLevel(),
            name,
            statement,
            sequence,
            unit,
            isExtensive,
            fromJson: true)
    {
    }

    /// <summary>Rebuilds a stored measure with its original identifier, even if it differs from the
    /// identifier derived from <paramref name="uri"/>.</summary>
    /// <param name="id">The identifier for the measure.</param>
    /// <param name="uri">A URI that uniquely identifies the measure.</param>
    /// <param name="measurementLevel">The measurement level of the values produced by this measure.</param>
    /// <param name="name">A short human-readable name for the measure.</param>
    /// <param name="statement">The statement assigned a value by an observation of this measure.</param>
    /// <param name="sequence">The order in which the measure should be displayed.</param>
    /// <param name="unit">The unit of the values as a UCUM code. It is permitted only when
    /// <paramref name="measurementLevel"/> is interval or ratio, and may be <see langword="null"/>
    /// there so that an older definition still reads.</param>
    /// <param name="isExtensive">Whether values add across disjoint parts. It is permitted only
    /// when <paramref name="measurementLevel"/> is ratio or absolute.</param>
    /// <exception cref="NotSupportedException">No named <see cref="MeasureType"/> carries
    /// <typeparamref name="TValue"/> values.</exception>
    /// <exception cref="ArgumentException"><paramref name="id"/> is invalid,
    /// <paramref name="measurementLevel"/> is uninitialized or is
    /// stronger than <typeparamref name="TValue"/> supports, or <paramref name="unit"/> or
    /// <paramref name="isExtensive"/> is not valid at that level.</exception>
    public static Measure<TValue> FromStoredDefinition(
        MeasureId id,
        Uri uri,
        MeasurementLevel measurementLevel,
        string name,
        string statement,
        uint sequence,
        string? unit = null,
        bool isExtensive = false)
    {
        return new Measure<TValue>(id, uri, measurementLevel, name, statement, sequence, unit, isExtensive);
    }

    /// <summary>Records an observation using <see cref="TimeProvider.System"/>.</summary>
    public Observation<TValue> CreateObservation(TValue value)
    {
        return Observation.Create(this, value);
    }

    /// <summary>Records an observation using the supplied clock.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider"/> is null.</exception>
    public Observation<TValue> CreateObservation(TValue value, TimeProvider timeProvider)
    {
        return Observation.Create(this, value, timeProvider);
    }

    IObservation<TValue> IMeasure<TValue>.CreateObservation(TValue value, TimeProvider timeProvider)
    {
        return CreateObservation(value, timeProvider);
    }

    // Runs before the base constructor, so that an unsupported value type fails when the measure is created.
    private static MeasurementLevel SupportedStrongestLevel()
    {
        MeasureTypeShapes.EnsureSupported<TValue>(hasParameter: false);
        return default(TValue).StrongestLevel;
    }
}

/// <summary>
/// A measure that produces observations carrying a value of type <typeparamref name="TValue"/>
/// qualified by a parameter of type <typeparamref name="TParam"/>.
/// </summary>
/// <typeparam name="TValue">The type of value assigned by an observation.</typeparam>
/// <typeparam name="TParam">The type of the parameter that qualifies the measure.</typeparam>
/// <remarks>
/// Parameterized measures support <see cref="Binary"/>, <see cref="BehaviorFrequency"/>,
/// <see cref="SpeechClarity"/> and <see cref="Completeness"/>. Constrain generic values to
/// <see cref="IParameterizedMeasureValue"/>. Any equatable struct can qualify a measure in memory.
/// Compact polymorphic JSON requires an <see cref="IObservationParameter"/> and a registered shape.
/// Check <see cref="ObservationShapeRegistry.TryGetShape{TValue, TParam}"/> on the registry used for storage.
/// Repeatable hashing also requires a parameter supported by the repeatable hash provider.
/// </remarks>
public sealed class Measure<TValue, TParam> : Measure, IMeasure<TValue, TParam>
    where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue
    where TParam : struct, IEquatable<TParam>
{
    /// <summary>
    /// Initializes a new <see cref="Measure{TValue, TParam}"/> with an identifier derived from <paramref name="uri"/>.
    /// </summary>
    /// <param name="uri">A URI that uniquely identifies the measure.</param>
    /// <param name="measurementLevel">The measurement level of the values produced by this measure.</param>
    /// <param name="name">A short human-readable name for the measure.</param>
    /// <param name="statement">The statement assigned a value by an observation of this measure.</param>
    /// <param name="sequence">The order in which the measure should be displayed.</param>
    /// <param name="unit">The unit of the values as a UCUM code, such as <c>min</c>. It is required
    /// when <paramref name="measurementLevel"/> is interval or ratio and not permitted otherwise.</param>
    /// <param name="isExtensive">Whether values add across disjoint parts, as words said do. It is
    /// permitted only when <paramref name="measurementLevel"/> is ratio or absolute.</param>
    /// <exception cref="NotSupportedException">No named <see cref="MeasureType"/> carries
    /// <typeparamref name="TValue"/> values.</exception>
    /// <exception cref="ArgumentException"><paramref name="measurementLevel"/> is uninitialized or is
    /// stronger than <typeparamref name="TValue"/> supports, or <paramref name="unit"/> or
    /// <paramref name="isExtensive"/> is not valid at that level.</exception>
    public Measure(
        Uri uri,
        MeasurementLevel measurementLevel,
        string name,
        string statement,
        uint sequence = default,
        string? unit = null,
        bool isExtensive = false)
        : base(uri, measurementLevel, SupportedStrongestLevel(), name, statement, sequence, unit, isExtensive)
    {
    }

    private Measure(
        MeasureId id,
        Uri uri,
        MeasurementLevel measurementLevel,
        string name,
        string statement,
        uint sequence,
        string? unit,
        bool isExtensive)
        : base(
            id,
            uri,
            measurementLevel,
            SupportedStrongestLevel(),
            name,
            statement,
            sequence,
            unit,
            isExtensive)
    {
    }

    [JsonConstructor]
#pragma warning disable CS0628 // External JSON source generators see private protected constructors in reference assemblies.
    private protected Measure(
#pragma warning restore CS0628
        Uri uri,
        MeasureId id,
        MeasurementLevel measurementLevel,
        string name,
        string statement,
        uint sequence,
        string? unit = null,
        bool isExtensive = false)
        : base(
            id,
            uri,
            measurementLevel,
            SupportedStrongestLevel(),
            name,
            statement,
            sequence,
            unit,
            isExtensive,
            fromJson: true)
    {
    }

    /// <summary>Rebuilds a stored measure with its original identifier, even if it differs from the
    /// identifier derived from <paramref name="uri"/>.</summary>
    /// <param name="id">The identifier for the measure.</param>
    /// <param name="uri">A URI that uniquely identifies the measure.</param>
    /// <param name="measurementLevel">The measurement level of the values produced by this measure.</param>
    /// <param name="name">A short human-readable name for the measure.</param>
    /// <param name="statement">The statement assigned a value by an observation of this measure.</param>
    /// <param name="sequence">The order in which the measure should be displayed.</param>
    /// <param name="unit">The unit of the values as a UCUM code. It is permitted only when
    /// <paramref name="measurementLevel"/> is interval or ratio, and may be <see langword="null"/>
    /// there so that an older definition still reads.</param>
    /// <param name="isExtensive">Whether values add across disjoint parts. It is permitted only
    /// when <paramref name="measurementLevel"/> is ratio or absolute.</param>
    /// <exception cref="NotSupportedException">No named <see cref="MeasureType"/> carries
    /// <typeparamref name="TValue"/> values.</exception>
    /// <exception cref="ArgumentException"><paramref name="id"/> is invalid,
    /// <paramref name="measurementLevel"/> is uninitialized or is
    /// stronger than <typeparamref name="TValue"/> supports, or <paramref name="unit"/> or
    /// <paramref name="isExtensive"/> is not valid at that level.</exception>
    public static Measure<TValue, TParam> FromStoredDefinition(
        MeasureId id,
        Uri uri,
        MeasurementLevel measurementLevel,
        string name,
        string statement,
        uint sequence,
        string? unit = null,
        bool isExtensive = false)
    {
        return new Measure<TValue, TParam>(id, uri, measurementLevel, name, statement, sequence, unit, isExtensive);
    }

    /// <summary>Records an observation using <see cref="TimeProvider.System"/>.</summary>
    public Observation<TValue, TParam> CreateObservation(TParam parameter, TValue value)
    {
        return Observation.Create(this, parameter, value);
    }

    /// <summary>Records an observation using the supplied clock.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider"/> is null.</exception>
    public Observation<TValue, TParam> CreateObservation(TParam parameter, TValue value, TimeProvider timeProvider)
    {
        return Observation.Create(this, parameter, value, timeProvider);
    }

    IObservation<TValue, TParam> IMeasure<TValue, TParam>.CreateObservation(
        TParam parameter,
        TValue value,
        TimeProvider timeProvider)
    {
        return CreateObservation(parameter, value, timeProvider);
    }

    // Runs before the base constructor, so that an unsupported value type fails when the measure is created.
    private static MeasurementLevel SupportedStrongestLevel()
    {
        MeasureTypeShapes.EnsureSupported<TValue>(hasParameter: true);
        return default(TValue).StrongestLevel;
    }
}

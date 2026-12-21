// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Axiotypic.Values.Primitives.Hashing;

namespace Indelvi.Observations;

/// <summary>
/// An observation records a value observed and the time of the observation, the meaning of which
/// is defined by a measure and, optionally, one or two parameters.
/// </summary>
/// <remarks>
/// An observation reads and writes as JSON with its <see cref="MeasureType"/> as the discriminator,
/// <c>d</c>. The shapes without a parameter are declared here. A shape with a parameter reads and writes
/// once its library's <see cref="ObservationShapeRegistry"/> modifies the JSON type info.
/// Use <see cref="ObservationShapeRegistry.CreateJsonOptions"/> to reject duplicate properties.
/// Every answer must include <c>v</c> and a parameterised answer must also include <c>p</c>,
/// even when the value or parameter is zero.
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "d")]
[JsonDerivedType(typeof(Observation<Binary>), (int)MeasureType.Binary)]
[JsonDerivedType(typeof(Observation<BehaviorFrequency>), (int)MeasureType.BehaviorFrequency)]
[JsonDerivedType(typeof(Observation<Count>), (int)MeasureType.Count)]
[JsonDerivedType(typeof(Observation<Amount>), (int)MeasureType.Amount)]
[JsonDerivedType(typeof(Observation<SpeechClarity>), (int)MeasureType.SpeechClarity)]
[JsonDerivedType(typeof(Observation<Completeness>), (int)MeasureType.Completeness)]
public abstract class Observation : IObservation, IEquatable<Observation>, IRepeatableHash64
{
    /// <summary>
    /// The earliest permitted value of <see cref="Time"/> for any observation.
    /// </summary>
    public static readonly DateTimeOffset MinimumObservationTime =
        new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// A reference floor timestamp for <see cref="Recorded"/> values.
    /// </summary>
    public static readonly DateTimeOffset MinimumRecordedTime =
        new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    internal const int TimeToleranceSeconds = 60;

    private int? _measurementHashCode;

    /// <summary>
    /// Initializes a new observation instance.
    /// </summary>
    protected Observation(IMeasure measure, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(measure);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var now = timeProvider.GetUtcNow();
        Guard.IsGreaterThanOrEqualTo(now, MinimumObservationTime, nameof(timeProvider));

        Id = ObservationId.GetRandomId();
        Time = now;
        MeasureId = measure.Id;
        Guard.IsNotDefault(MeasureId, nameof(measure));
    }

    /// <summary>
    /// Initializes a new historic observation instance.
    /// </summary>
    protected Observation(IMeasure measure, DateTimeOffset time, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(measure);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var now = timeProvider.GetUtcNow();

        Guard.IsInRange(time, MinimumObservationTime, now.AddSeconds(TimeToleranceSeconds));

        Id = ObservationId.GetRandomId();
        Time = time;
        Recorded = now;
        MeasureId = measure.Id;
        Guard.IsNotDefault(MeasureId, nameof(measure));

        Guard.IsLessThanOrEqualTo(Time, Recorded.Value.AddSeconds(TimeToleranceSeconds));
    }

    /// <summary>
    /// Initializes a new observation instance when deserializing.
    /// </summary>
    protected Observation(
        ObservationId id,
        DateTimeOffset time,
        DateTimeOffset? recorded,
        MeasureId measureId,
        TimeProvider timeProvider)
    {
        Guard.IsNotDefault(id);
        Guard.IsNotDefault(measureId);
        ArgumentNullException.ThrowIfNull(timeProvider);
        Guard.IsInRange(time, MinimumObservationTime, timeProvider.GetUtcNow().AddSeconds(TimeToleranceSeconds));

        if (recorded.HasValue)
        {
            Guard.IsLessThanOrEqualTo(time.TruncateToMillisecond(), recorded.Value.TruncateToMillisecond().AddSeconds(TimeToleranceSeconds));
        }

        Id = id;
        Time = time;
        Recorded = recorded;
        MeasureId = measureId;
    }

    /// <summary>
    /// Initializes a new observation from deserialized data. Unlike the
    /// <see cref="TimeProvider"/>-taking overload, this path does not validate
    /// <paramref name="time"/> against the receiver's wall-clock, since the
    /// sender's clock may differ. The timestamp checks enforce the
    /// <see cref="MinimumObservationTime"/> floor and allow up to one minute of clock
    /// difference when the recording time is present.
    /// </summary>
    private protected Observation(
        ObservationId id,
        DateTimeOffset time,
        DateTimeOffset? recorded,
        MeasureId measureId)
    {
        if (id == default)
        {
            throw new JsonException("An observation requires a valid identifier ('i').");
        }

        if (measureId == default)
        {
            throw new JsonException("An observation requires a valid measure identifier ('m').");
        }

        if (time < MinimumObservationTime)
        {
            throw new JsonException($"Observation time ('t') must be at or after {MinimumObservationTime:u}.");
        }

        Id = id;
        Time = time;
        Recorded = recorded;
        MeasureId = measureId;

        if (Recorded.HasValue && Time - Recorded.Value > TimeSpan.FromSeconds(TimeToleranceSeconds))
        {
            throw new JsonException($"Observation time ('t') exceeds recording time ('r') by more than {TimeToleranceSeconds} seconds.");
        }
    }

    private protected static TValue ValidateValue<TValue>(TValue value, bool fromJson = false)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        if (!TValue.IsDefaultValid && value.Equals(default))
        {
            if (fromJson)
            {
                throw new JsonException($"An observation requires a valid {typeof(TValue).Name} value ('v').");
            }

            throw new ArgumentException($"An uninitialised {typeof(TValue).Name} cannot be recorded.", nameof(value));
        }

        return value;
    }

    /// <summary>
    /// The record identifier within its source. New observations use a randomly generated identifier.
    /// Reuse it only for retransmissions of the same answer, including the original times.
    /// </summary>
    [JsonPropertyName("i")]
    [JsonPropertyOrder(-91000)]
    public ObservationId Id { get; }

    /// <summary>
    /// The time when the observation was made, in UTC to millisecond precision.
    /// </summary>
    [JsonPropertyName("t")]
    [JsonPropertyOrder(-89800)]
    [JsonConverter(typeof(UnixTimeMillisecondsJsonConverter))]
    public DateTimeOffset Time
    {
        get; private set => field = value.ToUniversalTime().TruncateToMillisecond();
    }

    /// <summary>
    /// The recording time, in UTC to millisecond precision. May be later than <see cref="Time"/> for
    /// a historical observation. If <see langword="null"/>, we assume the observation was recorded
    /// at the same time as it was made.
    /// </summary>
    [JsonPropertyName("r")]
    [JsonPropertyOrder(-89000)]
    [JsonConverter(typeof(UnixTimeMillisecondsJsonConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public DateTimeOffset? Recorded { get; private set => field = value?.ToUniversalTime().TruncateToMillisecond(); }

    /// <summary>
    /// The identifier for the measure.
    /// </summary>
    [JsonPropertyName("m")]
    [JsonPropertyOrder(-88000)]
    public MeasureId MeasureId { get; }

#pragma warning disable CA1033 // Subclasses supply these boxed values through the protected Get*Core methods.

    object IObservation.Value
    {
        get
        {
            var value = GetValueCore();

            if (value is null)
            {
                return ThrowHelper.ThrowInvalidOperationException<object>(
                    $"{nameof(Observation)}.{nameof(GetValueCore)} requires a non-null return value.");
            }

            return value;
        }
    }

    object? IObservation.Parameter => GetParameterCore();

    object? IObservation.Parameter2 => GetParameter2Core();

#pragma warning restore CA1033 // Interface methods should be callable by child types

    /// <summary>
    /// When overridden in a derived class, returns the boxed observation value used to implement
    /// <see cref="IObservation.Value"/>.
    /// </summary>
    protected abstract object GetValueCore();

    /// <summary>
    /// When overridden in a derived class, returns the boxed first parameter used to implement
    /// <see cref="IObservation.Parameter"/>, or <see langword="null"/> if the observation has no parameter.
    /// </summary>
    protected abstract object? GetParameterCore();

    /// <summary>
    /// When overridden in a derived class, returns the boxed second parameter used to implement
    /// <see cref="IObservation.Parameter2"/>, or <see langword="null"/> if the observation has no second parameter.
    /// </summary>
    protected abstract object? GetParameter2Core();

    /// <inheritdoc/>
    public abstract double ConvertValueToDouble();

    /// <inheritdoc/>
    public abstract decimal ConvertValueToDecimal();

    /// <summary>
    /// Gets a hash code for the measurement within the current process.
    /// </summary>
    /// <returns>A hash code for the measure and any parameters.</returns>
    /// <remarks>
    /// Observations without parameters hash the <see cref="MeasureId"/>. Derived types with parameters
    /// include those parameters. Hash collisions do not establish measurement equality.
    /// </remarks>
    public int GetMeasurementHashCode()
    {
        return _measurementHashCode ??= GetMeasurementHashCodeCore();
    }

    /// <summary>
    /// When overridden in a derived class, computes the value returned by <see cref="GetMeasurementHashCode"/>.
    /// The default implementation hashes only the <see cref="MeasureId"/>.
    /// </summary>
    /// <returns>A hash code that identifies the measurement (measure plus any parameters).</returns>
    protected virtual int GetMeasurementHashCodeCore()
    {
        return HashCode.Combine(MeasureId);
    }

    /// <inheritdoc/>
    public virtual bool Equals([NotNullWhen(true)] Observation? other)
    {
        return other is not null &&
            Id == other.Id &&
            Time == other.Time &&
            Recorded == other.Recorded &&
            MeasureId == other.MeasureId;
    }

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        return Equals(obj as Observation);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return HashCode.Combine(Id, Time, Recorded, MeasureId);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return $"{{ id: {Id}, time: {Time:u}, measure: {MeasureId} }}";
    }

    /// <summary>
    /// Creates an observation with a single measurement value.
    /// </summary>
    public static Observation<TValue> Create<TValue>(
        IMeasure<TValue> measure,
        TValue value)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        return Create(measure, value, TimeProvider.System);
    }

    /// <summary>
    /// Creates an observation with a single measurement value.
    /// </summary>
    public static Observation<TValue> Create<TValue>(
        IMeasure<TValue> measure,
        TValue value,
        TimeProvider timeProvider)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        return new Observation<TValue>(measure, value, timeProvider);
    }

    /// <summary>
    /// Creates an observation with a single measurement value recorded at a historical
    /// <paramref name="time"/>; the <see cref="Recorded"/> timestamp is set from
    /// <see cref="TimeProvider.System"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the observed value.</typeparam>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    public static Observation<TValue> CreateHistorical<TValue>(
        IMeasure<TValue> measure,
        TValue value,
        DateTimeOffset time)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        return CreateHistorical(measure, value, time, TimeProvider.System);
    }

    /// <summary>
    /// Creates an observation with a single measurement value recorded at a historical
    /// <paramref name="time"/>; the <see cref="Recorded"/> timestamp is obtained from
    /// <paramref name="timeProvider"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the observed value.</typeparam>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    /// <param name="timeProvider">The time provider used to obtain the recorded time.</param>
    public static Observation<TValue> CreateHistorical<TValue>(
        IMeasure<TValue> measure,
        TValue value,
        DateTimeOffset time,
        TimeProvider timeProvider)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        return new Observation<TValue>(measure, value, time, timeProvider);
    }

    /// <summary>
    /// Creates an observation with a single measurement value and a single parameter.
    /// </summary>
    public static Observation<TValue, TParam> Create<TValue, TParam>(
        IMeasure<TValue, TParam> measure,
        TParam parameter,
        TValue value)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>
    {
        return Create(measure, parameter, value, TimeProvider.System);
    }

    /// <summary>
    /// Creates an observation with a single measurement value and a single parameter.
    /// </summary>
    public static Observation<TValue, TParam> Create<TValue, TParam>(
        IMeasure<TValue, TParam> measure,
        TParam parameter,
        TValue value,
        TimeProvider timeProvider)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>
    {
        return new Observation<TValue, TParam>(measure, parameter, value, timeProvider);
    }

    /// <summary>
    /// Creates an observation with a single measurement value and a single parameter, recorded
    /// at a historical <paramref name="time"/>; the <see cref="Recorded"/> timestamp is set from
    /// <see cref="TimeProvider.System"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the observed value.</typeparam>
    /// <typeparam name="TParam">The type of the parameter.</typeparam>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="parameter">The parameter qualifying the observation.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    public static Observation<TValue, TParam> CreateHistorical<TValue, TParam>(
        IMeasure<TValue, TParam> measure,
        TParam parameter,
        TValue value,
        DateTimeOffset time)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>
    {
        return CreateHistorical(measure, parameter, value, time, TimeProvider.System);
    }

    /// <summary>
    /// Creates an observation with a single measurement value and a single parameter, recorded
    /// at a historical <paramref name="time"/>; the <see cref="Recorded"/> timestamp is obtained
    /// from <paramref name="timeProvider"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the observed value.</typeparam>
    /// <typeparam name="TParam">The type of the parameter.</typeparam>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="parameter">The parameter qualifying the observation.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    /// <param name="timeProvider">The time provider used to obtain the recorded time.</param>
    public static Observation<TValue, TParam> CreateHistorical<TValue, TParam>(
        IMeasure<TValue, TParam> measure,
        TParam parameter,
        TValue value,
        DateTimeOffset time,
        TimeProvider timeProvider)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>
    {
        return new Observation<TValue, TParam>(measure, parameter, value, time, timeProvider);
    }

    /// <summary>
    /// Returns a repeatable 64-bit hash that incorporates <see cref="Id"/>, <see cref="Time"/>,
    /// <see cref="Recorded"/> and <see cref="MeasureId"/>. Derived types extend this to also
    /// include the value and any parameters.
    /// </summary>
    public virtual ulong GetRepeatableHashCode()
    {
        var recordedHash = Recorded.HasValue
            ? RepeatableHash64Provider.Default.CombineHashCodes(
                1ul,
                RepeatableHash64Provider.Default.GetRepeatableHashCode(Recorded.Value))
            : 0ul;

        return RepeatableHash64Provider.Default.CombineHashCodes(
            RepeatableHash64Provider.Default.GetRepeatableHashCode(Id),
            RepeatableHash64Provider.Default.GetRepeatableHashCode(Time),
            recordedHash,
            RepeatableHash64Provider.Default.GetRepeatableHashCode(MeasureId));
    }
}

/// <summary>
/// An observation that records a value observed and the time of the observation, the meaning of which
/// is defined by a measure.
/// </summary>
/// <remarks>
/// An example of this type of measure is a yes/not measure of "[subject] can sit unsupported".
/// </remarks>
public sealed class Observation<TValue>
    : Observation,
      IObservation<TValue>,
      IEquatable<Observation<TValue>>
    where TValue : struct, IEquatable<TValue>, IObservationValue
{
    /// <summary>
    /// Initializes a new <see cref="Observation{TValue}"/> with a value and a timestamp obtained
    /// from <paramref name="timeProvider"/>.
    /// </summary>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="timeProvider">The time provider used to obtain the observation time.</param>
    public Observation(IMeasure<TValue> measure, TValue value, TimeProvider timeProvider)
        : base(measure, timeProvider)
    {
        Value = value;
    }

    /// <summary>
    /// Initializes a new <see cref="Observation{TValue}"/> with a value and an explicit historical
    /// <paramref name="time"/>; the <see cref="Observation.Recorded"/> timestamp is obtained from
    /// <paramref name="timeProvider"/>.
    /// </summary>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    /// <param name="timeProvider">The time provider used to obtain the recorded time.</param>
    public Observation(IMeasure<TValue> measure, TValue value, DateTimeOffset time, TimeProvider timeProvider)
        : base(measure, time, timeProvider)
    {
        Value = value;
    }

    /// <summary>
    /// Initializes a new observation instance when deserializing.
    /// </summary>
    /// <exception cref="JsonException">The identifiers, timestamps or value are invalid.</exception>
    [JsonConstructor]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public Observation(
        ObservationId id,
        DateTimeOffset time,
        DateTimeOffset? recorded,
        MeasureId measureId,
        TValue value)
        : base(id, time, recorded, measureId)
    {
        Value = ValidateValue(value, fromJson: true);
    }

    internal Observation(
        ObservationId id,
        DateTimeOffset time,
        MeasureId measureId,
        TValue value,
        TimeProvider timeProvider)
        : this(id, time, null, measureId, value, timeProvider)
    {
    }

    internal Observation(
        ObservationId id,
        DateTimeOffset time,
        DateTimeOffset? recorded,
        MeasureId measureId,
        TValue value,
        TimeProvider timeProvider)
        : base(id, time, recorded, measureId, timeProvider)
    {
        Value = value;
    }

    // System.Text.Json needs a writable accessor for required properties, even when constructor-bound.
    // An init accessor keeps the answer immutable after construction.
    /// <inheritdoc/>
    [JsonPropertyName("v")]
    [JsonPropertyOrder(-1)]
    [JsonRequired]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public TValue Value { get; init => field = ValidateValue(value); }

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        return Equals(obj as Observation<TValue>);
    }

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] Observation? other)
    {
        return Equals(other as Observation<TValue>);
    }

    /// <inheritdoc/>
    public bool Equals([NotNullWhen(true)] Observation<TValue>? other)
    {
        return other is not null &&
               Value.Equals(other.Value) &&
               base.Equals(other);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return HashCode.Combine(Value, base.GetHashCode());
    }

    /// <inheritdoc/>
    public override ulong GetRepeatableHashCode()
    {
        if (!RepeatableHash64Provider.Default.TryGetRepeatableHashCode(Value, out var valueHash))
        {
            ThrowHelper.ThrowInvalidOperationException(
                $"The {typeof(TValue).Name} type does not support repeatable hashing.");
            return 0u;
        }

        return RepeatableHash64Provider.Default.CombineHashCodes(
            base.GetRepeatableHashCode(),
            valueHash);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return $"{{ id: {Id}, time: {Time:u}, measure: {MeasureId}, value: {Value} }}";
    }

    /// <inheritdoc/>
    protected override object GetValueCore()
    {
        return Value;
    }

    /// <inheritdoc/>
    protected override object? GetParameterCore()
    {
        return null;
    }

    /// <inheritdoc/>
    protected override object? GetParameter2Core()
    {
        return null;
    }

    /// <inheritdoc/>
    public override double ConvertValueToDouble()
    {
        return Value.ConvertToDouble();
    }

    /// <inheritdoc/>
    public override decimal ConvertValueToDecimal()
    {
        return Value.ConvertToDecimal();
    }
}

/// <summary>
/// An observation that records a value observed and the time of the observation, the meaning of which
/// is defined by a measure and a single parameter.
/// </summary>
/// <remarks>
/// An example of this type of measure is a yes/no measure of "[subject] can say [word] independently"
/// (where [word] is the parameter value).
/// </remarks>
public sealed class Observation<TValue, TParam>
    : Observation,
      IObservation<TValue, TParam>,
      IEquatable<Observation<TValue, TParam>>
    where TValue : struct, IEquatable<TValue>, IObservationValue
    where TParam : struct, IEquatable<TParam>
{
    /// <summary>
    /// Initializes a new <see cref="Observation{TValue, TParam}"/> with a parameter and value, and a
    /// timestamp obtained from <paramref name="timeProvider"/>.
    /// </summary>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="parameter">The parameter qualifying the observation.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="timeProvider">The time provider used to obtain the observation time.</param>
    public Observation(
        IMeasure<TValue, TParam> measure,
        TParam parameter,
        TValue value,
        TimeProvider timeProvider)
        : base(measure, timeProvider)
    {
        Parameter = parameter;
        Value = value;
    }

    /// <summary>
    /// Initializes a new <see cref="Observation{TValue, TParam}"/> with a parameter, value and an
    /// explicit historical <paramref name="time"/>; the <see cref="Observation.Recorded"/> timestamp
    /// is obtained from <paramref name="timeProvider"/>.
    /// </summary>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="parameter">The parameter qualifying the observation.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    /// <param name="timeProvider">The time provider used to obtain the recorded time.</param>
    public Observation(
        IMeasure<TValue, TParam> measure,
        TParam parameter,
        TValue value,
        DateTimeOffset time,
        TimeProvider timeProvider)
        : base(measure, time, timeProvider)
    {
        Parameter = parameter;
        Value = value;
    }

    /// <summary>
    /// Initializes a new observation instance when deserializing.
    /// </summary>
    /// <exception cref="JsonException">The identifiers, timestamps or value are invalid.</exception>
    [JsonConstructor]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public Observation(
        ObservationId id,
        DateTimeOffset time,
        DateTimeOffset? recorded,
        MeasureId measureId,
        TParam parameter,
        TValue value)
        : base(id, time, recorded, measureId)
    {
        Parameter = parameter;
        Value = ValidateValue(value, fromJson: true);
    }

    /// <summary>
    /// Initializes a new <see cref="Observation{TValue, TParam}"/> from previously recorded data with
    /// no explicit recorded timestamp. The <paramref name="time"/> is validated against the receiver's
    /// wall clock supplied by <paramref name="timeProvider"/>.
    /// </summary>
    /// <param name="id">The identifier of the observation.</param>
    /// <param name="time">The time at which the observation was made.</param>
    /// <param name="measureId">The identifier of the measure.</param>
    /// <param name="parameter">The parameter qualifying the observation.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="timeProvider">The time provider used to validate <paramref name="time"/>.</param>
    public Observation(
        ObservationId id,
        DateTimeOffset time,
        MeasureId measureId,
        TParam parameter,
        TValue value,
        TimeProvider timeProvider)
        : this(id, time, null, measureId, parameter, value, timeProvider)
    {
    }

    /// <summary>
    /// Initializes a new <see cref="Observation{TValue, TParam}"/> from previously recorded data with
    /// an explicit <paramref name="recorded"/> timestamp. The <paramref name="time"/> is validated
    /// against the receiver's wall clock supplied by <paramref name="timeProvider"/>.
    /// </summary>
    /// <param name="id">The identifier of the observation.</param>
    /// <param name="time">The time at which the observation was made.</param>
    /// <param name="recorded">The time at which the observation was recorded, if different from <paramref name="time"/>.</param>
    /// <param name="measureId">The identifier of the measure.</param>
    /// <param name="parameter">The parameter qualifying the observation.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="timeProvider">The time provider used to validate <paramref name="time"/>.</param>
    public Observation(
        ObservationId id,
        DateTimeOffset time,
        DateTimeOffset? recorded,
        MeasureId measureId,
        TParam parameter,
        TValue value,
        TimeProvider timeProvider)
        : base(id, time, recorded, measureId, timeProvider)
    {
        Parameter = parameter;
        Value = value;
    }

    /// <inheritdoc/>
    [JsonPropertyName("p")]
    [JsonPropertyOrder(-100)]
    [JsonRequired]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public TParam Parameter { get; init; }

    /// <inheritdoc/>
    [JsonPropertyName("v")]
    [JsonPropertyOrder(-1)]
    [JsonRequired]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public TValue Value { get; init => field = ValidateValue(value); }

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        return Equals(obj as Observation<TValue, TParam>);
    }

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] Observation? other)
    {
        return Equals(other as Observation<TValue, TParam>);
    }

    /// <inheritdoc/>
    public bool Equals([NotNullWhen(true)] Observation<TValue, TParam>? other)
    {
        return other is not null &&
            Parameter.Equals(other.Parameter) &&
            Value.Equals(other.Value) &&
            base.Equals(other);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return HashCode.Combine(Parameter, Value, base.GetHashCode());
    }

    /// <inheritdoc/>
    public override ulong GetRepeatableHashCode()
    {
        if (!RepeatableHash64Provider.Default.TryGetRepeatableHashCode(Parameter, out var paramHash))
        {
            ThrowHelper.ThrowInvalidOperationException(
                $"The {typeof(TParam).Name} type does not support repeatable hashing.");
            return 0u;
        }

        if (!RepeatableHash64Provider.Default.TryGetRepeatableHashCode(Value, out var valueHash))
        {
            ThrowHelper.ThrowInvalidOperationException(
                $"The {typeof(TValue).Name} type does not support repeatable hashing.");
            return 0u;
        }

        return RepeatableHash64Provider.Default.CombineHashCodes(
            base.GetRepeatableHashCode(),
            paramHash,
            valueHash);
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return $"{{ id: {Id}, time: {Time:u}, measure: {MeasureId}, parameter: {Parameter}, value: {Value} }}";
    }

    /// <inheritdoc />
    protected override int GetMeasurementHashCodeCore()
    {
        return HashCode.Combine(base.GetMeasurementHashCodeCore(), Parameter);
    }

    /// <inheritdoc/>
    protected override object GetValueCore()
    {
        return Value;
    }

    /// <inheritdoc/>
    protected override object? GetParameterCore()
    {
        return Parameter;
    }

    /// <inheritdoc/>
    protected override object? GetParameter2Core()
    {
        return null;
    }

    /// <inheritdoc/>
    public override double ConvertValueToDouble()
    {
        return Value.ConvertToDouble();
    }

    /// <inheritdoc/>
    public override decimal ConvertValueToDecimal()
    {
        return Value.ConvertToDecimal();
    }
}

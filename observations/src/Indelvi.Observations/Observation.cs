// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Axiotypic.Hashing;

namespace Indelvi.Observations;

/// <summary>
/// An observation records a value observed and the time of the observation, the meaning of which
/// is defined by a measure and, optionally, a parameter.
/// </summary>
/// <remarks>
/// An observation reads and writes as JSON with its <see cref="MeasureType"/> as the discriminator,
/// <c>d</c>. The shapes without a parameter are declared here. A shape with a parameter reads and writes
/// once an <see cref="ObservationShapeRegistry"/> that includes it modifies the JSON type info.
/// Use <see cref="ObservationShapeRegistry.CreateJsonOptions"/> to reject duplicate properties.
/// Every answer must include <c>v</c> and a parameterized answer must also include <c>p</c>,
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
    /// <remarks>Observations do not enforce this. An application can use it to check its own records.</remarks>
    public static readonly DateTimeOffset MinimumRecordedTime =
        new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    internal const int TimeToleranceSeconds = 60;

    /// <summary>
    /// The most by which <see cref="Time"/> can follow <see cref="Recorded"/>, which allows for a difference
    /// between the clocks that supplied them.
    /// </summary>
    public static TimeSpan RecordedTimeTolerance { get; } = TimeSpan.FromSeconds(TimeToleranceSeconds);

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
        EnsureInitialized(MeasureId, nameof(measure));
    }

    /// <summary>
    /// Initializes a new historic observation instance.
    /// </summary>
    protected Observation(IMeasure measure, DateTimeOffset time, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(measure);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var now = timeProvider.GetUtcNow();

        ValidateTime(time, now);

        Id = ObservationId.GetRandomId();
        Time = time;
        Recorded = now;
        MeasureId = measure.Id;
        EnsureInitialized(MeasureId, nameof(measure));
    }

    /// <summary>
    /// Initializes an observation from recorded data, checking its times against each other and against
    /// <paramref name="timeProvider"/>.
    /// </summary>
    protected Observation(
        ObservationId id,
        DateTimeOffset time,
        DateTimeOffset? recorded,
        MeasureId measureId,
        TimeProvider timeProvider)
    {
        EnsureInitialized(id, nameof(id));
        EnsureInitialized(measureId, nameof(measureId));
        ArgumentNullException.ThrowIfNull(timeProvider);
        ValidateTime(time, timeProvider.GetUtcNow());

        if (recorded.HasValue)
        {
            ValidateTime(TruncateToMillisecond(time), TruncateToMillisecond(recorded.Value));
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

        if (Recorded.HasValue && ExceedsTolerance(Time, Recorded.Value))
        {
            throw new JsonException($"Observation time ('t') exceeds recording time ('r') by more than {TimeToleranceSeconds} seconds.");
        }
    }

    // Guard.IsNotDefault puts the value in its message, and an uninitialized identifier throws when formatted.
    private static void EnsureInitialized<TId>(TId id, string argument)
        where TId : struct, IEquatable<TId>
    {
        if (id.Equals(default))
        {
            throw new ArgumentException($"An observation requires an initialized {typeof(TId).Name}.", argument);
        }
    }

    // Subtract rather than add, which overflows near the latest representable time.
    internal static bool ExceedsTolerance(DateTimeOffset time, DateTimeOffset recorded)
    {
        return time - recorded > RecordedTimeTolerance;
    }

    // JSON carries times in whole milliseconds.
    private static DateTimeOffset TruncateToMillisecond(DateTimeOffset value)
    {
        return value.AddTicks(-value.Ticks % TimeSpan.TicksPerMillisecond);
    }

    private static void ValidateTime(DateTimeOffset time, DateTimeOffset recorded)
    {
        Guard.IsGreaterThanOrEqualTo(time, MinimumObservationTime);

        if (ExceedsTolerance(time, recorded))
        {
            throw new ArgumentOutOfRangeException(nameof(time), time,
                $"The observation time exceeds the recording time by more than {TimeToleranceSeconds} seconds.");
        }
    }

    private protected static TValue ValidateValue<TValue>(TValue value, bool hasParameter, bool fromJson = false)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        MeasureTypeShapes.EnsureSupported<TValue>(hasParameter);
        if (!TValue.IsDefaultValid && value.Equals(default))
        {
            if (fromJson)
            {
                throw new JsonException($"An observation requires a valid {typeof(TValue).Name} value ('v').");
            }

            throw new ArgumentException($"An uninitialized {typeof(TValue).Name} cannot be recorded.", nameof(value));
        }

        return value;
    }

    // An uninitialized identifier cannot be written as JSON and read back.
    private protected static TParam ValidateParameter<TParam>(TParam parameter, bool fromJson = false)
        where TParam : struct, IEquatable<TParam>
    {
        if (parameter.Equals(default) && typeof(TParam).IsAssignableTo(typeof(IObservationParameter))
            && !HasIdentifier((IObservationParameter)parameter))
        {
            if (fromJson)
            {
                throw new JsonException($"An observation requires a valid {typeof(TParam).Name} parameter ('p').");
            }

            throw new ArgumentException($"An uninitialized {typeof(TParam).Name} cannot identify what was observed.", nameof(parameter));
        }

        return parameter;
    }

    private static bool HasIdentifier(IObservationParameter parameter)
    {
        try
        {
            return parameter.ParameterType switch
            {
                MeasurementParameterType.Integer => parameter.GetIntegerId() <= IObservationParameter.MaxIntegerId,
                MeasurementParameterType.Text => !parameter.GetTextId().IsEmpty,
                _ => false,
            };
        }
        catch (ParameterTypeMismatchException)
        {
            return false;
        }
    }

    /// <summary>
    /// The record identifier within its source. New observations use a randomly generated identifier.
    /// Reuse it only for retransmissions of the same answer, including the original times.
    /// </summary>
    [JsonPropertyName("i")]
    [JsonPropertyOrder(-91000)]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public ObservationId Id { get; }

    /// <summary>
    /// The time when the observation was made, in UTC to millisecond precision.
    /// </summary>
    [JsonPropertyName("t")]
    [JsonPropertyOrder(-89800)]
    [JsonConverter(typeof(UnixTimeMillisecondsJsonConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public DateTimeOffset Time
    {
        get; private set => field = TruncateToMillisecond(value.ToUniversalTime());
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
    public DateTimeOffset? Recorded
    {
        get; private set => field = value is { } recorded ? TruncateToMillisecond(recorded.ToUniversalTime()) : null;
    }

    /// <summary>
    /// The identifier for the measure.
    /// </summary>
    [JsonPropertyName("m")]
    [JsonPropertyOrder(-88000)]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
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

#pragma warning restore CA1033 // Interface methods should be callable by child types

    /// <summary>
    /// When overridden in a derived class, returns the boxed observation value used to implement
    /// <see cref="IObservation.Value"/>.
    /// </summary>
    protected abstract object GetValueCore();

    /// <summary>
    /// When overridden in a derived class, returns the boxed parameter used to implement
    /// <see cref="IObservation.Parameter"/>, or <see langword="null"/> if the observation has no parameter.
    /// </summary>
    protected abstract object? GetParameterCore();

    /// <inheritdoc/>
    public abstract double ConvertValueToDouble();

    /// <inheritdoc/>
    public abstract decimal ConvertValueToDecimal();

    /// <summary>
    /// Gets a hash code for the measurement within the current process.
    /// </summary>
    /// <returns>A hash code for the measure and any parameter.</returns>
    /// <remarks>
    /// The built-in observation types use the same hash as <see cref="ObservationEqualityComparer.Measurement"/>.
    /// Use that comparer to group observations. Use <see cref="GetRepeatableHashCode"/> for a repeatable hash
    /// of the full observation, including its value and times.
    /// </remarks>
    public int GetMeasurementHashCode()
    {
        // Do not cache this. A nullable field is not written atomically, so another thread can read zero.
        return GetMeasurementHashCodeCore();
    }

    /// <summary>
    /// When overridden in a derived class, computes the value returned by <see cref="GetMeasurementHashCode"/>.
    /// The default implementation hashes only the <see cref="MeasureId"/>.
    /// </summary>
    /// <returns>A hash code that identifies the measurement (the measure and any parameter).</returns>
    protected virtual int GetMeasurementHashCodeCore()
    {
        return HashCode.Combine(MeasureId);
    }

    // The measurement comparers group and order observations with these. A type with a parameter overrides them
    // to avoid boxing it. The results match those from the boxed IObservation.Parameter, so that other
    // implementations of IObservation can share a set.
    internal virtual bool HasSameParameter(Observation other)
    {
        return Equals(GetParameterCore(), other.GetParameterCore());
    }

    internal virtual int CompareParameter(Observation other)
    {
        return ObservationComparer.CompareParameters(GetParameterCore(), other.GetParameterCore());
    }

    internal virtual int GetMeasurementKeyHashCode()
    {
        return HashCode.Combine(MeasureId, GetParameterCore());
    }

    /// <inheritdoc/>
    /// <remarks>
    /// This compares the type, identifier, times and measure. Derived types also compare their value and
    /// any parameter.
    /// </remarks>
    public virtual bool Equals([NotNullWhen(true)] Observation? other)
    {
        return other is not null &&
            GetType() == other.GetType() &&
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
    /// <exception cref="ArgumentException">The measure identifier or value is uninitialized, or a time is out of range.</exception>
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
    /// <exception cref="ArgumentException">The measure identifier or value is uninitialized, or a time is out of range.</exception>
    public static Observation<TValue> Create<TValue>(
        IMeasure<TValue> measure,
        TValue value,
        TimeProvider timeProvider)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        return new Observation<TValue>(measure, value, timeProvider);
    }

    /// <summary>
    /// Creates an observation that was made at an earlier <paramref name="time"/> and is recorded now, by
    /// <see cref="TimeProvider.System"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the observed value.</typeparam>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    /// <exception cref="ArgumentException">The measure identifier or value is uninitialized, or a time is out of range.</exception>
    public static Observation<TValue> CreateHistorical<TValue>(
        IMeasure<TValue> measure,
        TValue value,
        DateTimeOffset time)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        return CreateHistorical(measure, value, time, TimeProvider.System);
    }

    /// <summary>
    /// Creates an observation that was made at an earlier <paramref name="time"/> and is recorded now, by
    /// <paramref name="timeProvider"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the observed value.</typeparam>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    /// <param name="timeProvider">The time provider used to obtain the recorded time.</param>
    /// <exception cref="ArgumentException">The measure identifier or value is uninitialized, or a time is out of range.</exception>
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
    /// <exception cref="ArgumentException">The measure identifier, parameter or value is uninitialized, or a time is out of range.</exception>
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
    /// <exception cref="ArgumentException">The measure identifier, parameter or value is uninitialized, or a time is out of range.</exception>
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
    /// Creates an observation with a parameter that was made at an earlier <paramref name="time"/> and is
    /// recorded now, by <see cref="TimeProvider.System"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the observed value.</typeparam>
    /// <typeparam name="TParam">The type of the parameter.</typeparam>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="parameter">The parameter qualifying the observation.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    /// <exception cref="ArgumentException">The measure identifier, parameter or value is uninitialized, or a time is out of range.</exception>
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
    /// Creates an observation with a parameter that was made at an earlier <paramref name="time"/> and is
    /// recorded now, by <paramref name="timeProvider"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the observed value.</typeparam>
    /// <typeparam name="TParam">The type of the parameter.</typeparam>
    /// <param name="measure">The measure the observation is for.</param>
    /// <param name="parameter">The parameter qualifying the observation.</param>
    /// <param name="value">The observed value.</param>
    /// <param name="time">The time at which the observation was originally made.</param>
    /// <param name="timeProvider">The time provider used to obtain the recorded time.</param>
    /// <exception cref="ArgumentException">The measure identifier, parameter or value is uninitialized, or a time is out of range.</exception>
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
    /// include the value and any parameter.
    /// </summary>
    /// <exception cref="InvalidOperationException">The type of the value or parameter does not support repeatable
    /// hashing.</exception>
    public virtual ulong GetRepeatableHashCode()
    {
        var recordedHash = Recorded.HasValue
            ? RepeatableHash64Provider.Default.CombineHashCodes(
                1ul,
                RepeatableHash64Provider.Default.GetRepeatableHashCode(Recorded.Value))
            : 0ul;

        return RepeatableHash64Provider.Default.CombineHashCodes(
            RepeatableHash64Provider.Default.GetRepeatableHashCode(Id.ToInt64()),
            RepeatableHash64Provider.Default.GetRepeatableHashCode(Time),
            recordedHash,
            RepeatableHash64Provider.Default.GetRepeatableHashCode(MeasureId.ToInt64()));
    }

    private protected static ulong GetComponentHashCode<T>(T component)
        where T : struct
    {
        return RepeatableHash64Provider.Default.TryGetRepeatableHashCode(component, out var hash)
            ? hash
            : ThrowHelper.ThrowInvalidOperationException<ulong>(
                $"The {typeof(T).Name} type does not support repeatable hashing.");
    }
}

/// <summary>
/// An observation that records a value observed and the time of the observation, the meaning of which
/// is defined by a measure.
/// </summary>
/// <remarks>
/// For example, a <see cref="Binary"/> value can answer "[subject] can sit unsupported".
/// See <see cref="Measure{TValue}"/> for the supported values.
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
    /// <exception cref="ArgumentException">The measure identifier or value is uninitialized, or a time is out of range.</exception>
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
    /// <exception cref="ArgumentException">The measure identifier or value is uninitialized, or a time is out of range.</exception>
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
        Value = ValidateValue(value, hasParameter: false, fromJson: true);
    }

    // System.Text.Json needs a writable accessor for required properties, even when constructor-bound.
    // An init accessor keeps the answer immutable after construction.
    /// <inheritdoc/>
    [JsonPropertyName("v")]
    [JsonPropertyOrder(-1)]
    [JsonRequired]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public TValue Value { get; init => field = ValidateValue(value, hasParameter: false); }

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
        return RepeatableHash64Provider.Default.CombineHashCodes(
            base.GetRepeatableHashCode(),
            GetComponentHashCode(Value));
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
    protected override int GetMeasurementHashCodeCore()
    {
        return GetMeasurementKeyHashCode();
    }

    /// <inheritdoc/>
    public override double ConvertValueToDouble()
    {
        return ObservationValueNumber.ToDouble(Value);
    }

    /// <inheritdoc/>
    public override decimal ConvertValueToDecimal()
    {
        return ObservationValueNumber.ToDecimal(Value);
    }
}

/// <summary>
/// An observation that records a value observed and the time of the observation, the meaning of which
/// is defined by a measure and a single parameter.
/// </summary>
/// <remarks>
/// For example, a <see cref="Binary"/> value can answer "[subject] can say [word] independently", where
/// [word] is the parameter.
/// See <see cref="Measure{TValue, TParam}"/> for the supported values and the requirements for storing parameters.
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
    /// <exception cref="ArgumentException">The measure identifier, parameter or value is uninitialized, or a time is out of range.</exception>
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
    /// <exception cref="ArgumentException">The measure identifier, parameter or value is uninitialized, or a time is out of range.</exception>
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
    /// <exception cref="JsonException">The identifiers, timestamps, parameter or value are invalid.</exception>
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
        Parameter = ValidateParameter(parameter, fromJson: true);
        Value = ValidateValue(value, hasParameter: true, fromJson: true);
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
    /// <exception cref="ArgumentException">The measure identifier, parameter or value is uninitialized, or a time is out of range.</exception>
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
    /// <exception cref="ArgumentException">The measure identifier, parameter or value is uninitialized, or a time is out of range.</exception>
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
    public TParam Parameter { get; init => field = ValidateParameter(value); }

    /// <inheritdoc/>
    [JsonPropertyName("v")]
    [JsonPropertyOrder(-1)]
    [JsonRequired]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public TValue Value { get; init => field = ValidateValue(value, hasParameter: true); }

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
        return RepeatableHash64Provider.Default.CombineHashCodes(
            base.GetRepeatableHashCode(),
            GetComponentHashCode(Parameter),
            GetComponentHashCode(Value));
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return $"{{ id: {Id}, time: {Time:u}, measure: {MeasureId}, parameter: {Parameter}, value: {Value} }}";
    }

    /// <inheritdoc/>
    protected override int GetMeasurementHashCodeCore()
    {
        return GetMeasurementKeyHashCode();
    }

    internal override bool HasSameParameter(Observation other)
    {
        return other is Observation<TValue, TParam> same
            ? Parameter.Equals(same.Parameter)
            : base.HasSameParameter(other);
    }

    internal override int CompareParameter(Observation other)
    {
        if (other is not Observation<TValue, TParam> same)
        {
            return base.CompareParameter(other);
        }

        return Parameter.Equals(same.Parameter)
            ? 0
            : ObservationComparer.OrderUnequalParameters(Parameter, same.Parameter);
    }

    internal override int GetMeasurementKeyHashCode()
    {
        return HashCode.Combine(MeasureId, Parameter);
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
    public override double ConvertValueToDouble()
    {
        return ObservationValueNumber.ToDouble(Value);
    }

    /// <inheritdoc/>
    public override decimal ConvertValueToDecimal()
    {
        return ObservationValueNumber.ToDecimal(Value);
    }
}

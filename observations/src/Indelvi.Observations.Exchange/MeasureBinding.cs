// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Clarity = Indelvi.Observations.SpeechClarity;
using Completion = Indelvi.Observations.Completeness;
using Definition = Axiotypic.Measurements.Variable;
using Frequency = Indelvi.Observations.BehaviorFrequency;
using Truth = Indelvi.Observations.Binary;

namespace Indelvi.Observations;

/// <summary>An association between a local measure, a shared variable and a procedure.</summary>
/// <remarks>
/// Create a binding with one of the static methods, which check the measure against the stored
/// representation, and pass it to <see cref="MeasureCatalog.Create"/>. A binding is immutable.
/// </remarks>
public sealed class MeasureBinding
{
    private static readonly ValueCodec<Clarity, byte> s_clarityCodec = new(v => v.GetCategory(), Clarity.FromValue);
    private static readonly ValueCodec<Completion, byte> s_completionCodec = new(v => v.GetCategory(), Completion.FromValue);
    private static readonly ValueCodec<Frequency, byte> s_frequencyCodec = new(v => v.GetCategory(), Frequency.FromValue);
    private static readonly ValueCodec<Truth, bool> s_binaryCodec = new(v => v.ToBoolean(), Truth.FromBoolean);
    private static readonly ValueCodec<Amount, decimal> s_amountCodec = new(v => v.GetAmount(), v => new Amount(v));
    private static readonly ValueCodec<Count, ulong> s_countCodec = new(v => v.GetCount(), v => new Count(v));

    private readonly Func<ObservationShape, AggregationRule, IExchangeRegistration> _register;

    private MeasureBinding(Measure measure, IVariableDefinition variable, string procedureKey, Type observationType,
        object? targetIdentity, Func<ObservationShape, AggregationRule, IExchangeRegistration> register,
        AggregationRule aggregation)
    {
        Measure = measure;
        Variable = variable;
        ProcedureKey = procedureKey;
        ObservationType = observationType;
        TargetIdentity = targetIdentity;
        _register = register;
        Aggregation = aggregation;
    }

    /// <summary>The local measure, including its compact identifier.</summary>
    public Measure Measure { get; }

    /// <summary>The exact shared definition, including its revision.</summary>
    public IVariableDefinition Variable { get; }

    /// <summary>The protocol and version under which answers are collected.</summary>
    public string ProcedureKey { get; }

    /// <summary>The applicable aggregation rule. A new binding permits descriptive summaries only.</summary>
    public AggregationRule Aggregation { get; }

    internal Type ObservationType { get; }

    internal object? TargetIdentity { get; }

    /// <summary>Creates a new binding after checking the rule against the measure and stored representation.</summary>
    /// <param name="rule">The aggregation rule that the protocol permits.</param>
    /// <exception cref="ArgumentNullException"><paramref name="rule"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The measure is not extensive, or its kind or scale does not suit the rule.</exception>
    public MeasureBinding WithAggregation(AggregationRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (!rule.Permits(this))
        {
            throw new ArgumentException("The rule requires an extensive measure of the corresponding kind and scale.", nameof(rule));
        }

        return new(Measure, Variable, ProcedureKey, ObservationType, TargetIdentity, _register, rule);
    }

    internal IExchangeRegistration Register(ObservationShape shape)
    {
        return _register(shape, Aggregation);
    }

    // Measure.Equals compares identifiers alone. Check how each measure represents an answer as well.
    internal static bool HasSameDefinition(Measure left, Measure right)
    {
        return left.GetType() == right.GetType() && left.Uri.ToString() == right.Uri.ToString() &&
            left.MeasurementLevel == right.MeasurementLevel && left.IsExtensive == right.IsExtensive &&
            left.Unit == right.Unit;
    }

    /// <summary>Binds a duration with inclusive bounds from zero through the maximum in the declared unit.</summary>
    /// <exception cref="ArgumentException">The measure has no known duration unit, or the maximum is not a valid
    /// <see cref="Amount"/>.</exception>
    public static MeasureBinding Duration(Measure<Amount> measure, DefinitionId id, string procedureKey, decimal maximum)
    {
        var unit = DurationUnit(measure);
        if (!Amount.IsValidValue(maximum))
        {
            throw new ArgumentException("The maximum must fit the local amount range.", nameof(maximum));
        }

        var variable = Definition.Quantity(id, Scale(measure), unit, new NumericDomain<decimal>(0m, maximum));
        return Plain(measure, variable, procedureKey, s_amountCodec);
    }

    /// <summary>Binds a duration to an existing definition with the same unit, scale and representable bounds.</summary>
    /// <exception cref="ArgumentException">The measure has no known duration unit, or the definition does not match it.</exception>
    public static MeasureBinding Duration(Measure<Amount> measure, VariableDefinition<decimal> variable, string procedureKey)
    {
        ArgumentNullException.ThrowIfNull(variable);
        var unit = DurationUnit(measure);
        if (variable.StorageUnit != unit || variable.Scale != Scale(measure) ||
            variable.Domain is not NumericDomain<decimal> range ||
            !Amount.IsValidValue(range.Minimum) || !Amount.IsValidValue(range.Maximum))
        {
            throw new ArgumentException("The duration definition must match the unit, level and supported amount range.", nameof(variable));
        }

        return Plain(measure, variable, procedureKey, s_amountCodec);
    }

    /// <summary>Binds a speech clarity rating with stable category keys.</summary>
    public static MeasureBinding SpeechClarity(Measure<Clarity> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, ClarityVariable(measure, id), procedureKey, s_clarityCodec);
    }

    /// <summary>Binds a clarity rating to an existing, compatible codebook.</summary>
    /// <exception cref="ArgumentException">The codebook or scale of the definition differs.</exception>
    public static MeasureBinding SpeechClarity(Measure<Clarity> measure, VariableDefinition<byte> variable, string procedureKey)
    {
        return Plain(measure, CheckClarity(measure, variable), procedureKey, s_clarityCodec);
    }

    /// <summary>Binds speech clarity for a typed target such as a word.</summary>
    public static MeasureBinding SpeechClarity<TParam>(Measure<Clarity, TParam> measure, DefinitionId id,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, ClarityVariable(measure, id), procedureKey, target, s_clarityCodec);
    }

    /// <summary>Binds targeted speech clarity to an existing, compatible codebook.</summary>
    /// <exception cref="ArgumentException">The codebook or scale of the definition differs.</exception>
    public static MeasureBinding SpeechClarity<TParam>(Measure<Clarity, TParam> measure, VariableDefinition<byte> variable,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, CheckClarity(measure, variable), procedureKey, target, s_clarityCodec);
    }

    /// <summary>Binds a completeness rating.</summary>
    public static MeasureBinding Completeness(Measure<Completion> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, CompletionVariable(measure, id), procedureKey, s_completionCodec);
    }

    /// <summary>Binds a completeness rating for a typed target.</summary>
    public static MeasureBinding Completeness<TParam>(Measure<Completion, TParam> measure, DefinitionId id,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, CompletionVariable(measure, id), procedureKey, target, s_completionCodec);
    }

    /// <summary>Binds a frequency rating, including the valid zero response Never.</summary>
    public static MeasureBinding BehaviorFrequency(Measure<Frequency> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, FrequencyVariable(measure, id), procedureKey, s_frequencyCodec);
    }

    /// <summary>Binds a frequency rating for a typed target.</summary>
    public static MeasureBinding BehaviorFrequency<TParam>(Measure<Frequency, TParam> measure, DefinitionId id,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, FrequencyVariable(measure, id), procedureKey, target, s_frequencyCodec);
    }

    /// <summary>Binds the false and true answers, in that order for an ordinal measure.</summary>
    public static MeasureBinding Binary(Measure<Truth> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, BinaryVariable(measure, id), procedureKey, s_binaryCodec);
    }

    /// <summary>Binds the false and true answers for a typed target.</summary>
    public static MeasureBinding Binary<TParam>(Measure<Truth, TParam> measure, DefinitionId id,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, BinaryVariable(measure, id), procedureKey, target, s_binaryCodec);
    }

    /// <summary>Binds an absolute count within the compact representation's integer range.</summary>
    /// <exception cref="ArgumentException">The level of the measure is not absolute.</exception>
    public static MeasureBinding AbsoluteCount(Measure<Count> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, CountVariable(measure, id), procedureKey, s_countCodec);
    }

    private static MeasureBinding Plain<TValue, TStored>(Measure<TValue> measure, VariableDefinition<TStored> variable,
        string procedureKey, ValueCodec<TValue, TStored> codec)
        where TValue : struct, IEquatable<TValue>, IMeasureValue where TStored : notnull
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(procedureKey);
        return new MeasureBinding(measure, variable, procedureKey, typeof(Observation<TValue>), null,
            (shape, rule) => new RegisteredMeasure<TValue, TStored>(measure, variable, procedureKey, shape, codec, rule),
            AggregationRule.Descriptive);
    }

    private static MeasureBinding Targeted<TValue, TParam, TStored>(Measure<TValue, TParam> measure,
        VariableDefinition<TStored> variable, string procedureKey, TargetCodec<TParam> target,
        ValueCodec<TValue, TStored> codec)
        where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(procedureKey);
        ArgumentNullException.ThrowIfNull(target);
        return new MeasureBinding(measure, variable, procedureKey, typeof(Observation<TValue, TParam>), target.Identity,
            (shape, rule) => new RegisteredMeasure<TValue, TParam, TStored>(measure, variable, procedureKey, shape, target, codec, rule),
            AggregationRule.Descriptive);
    }

    private static MeasurementScale Scale(Measure measure)
    {
        ArgumentNullException.ThrowIfNull(measure);
        var level = measure.MeasurementLevel;
        if (level == MeasurementLevel.Nominal)
        {
            return MeasurementScale.Nominal;
        }

        if (level == MeasurementLevel.Ordinal)
        {
            return MeasurementScale.Ordinal;
        }

        if (level == MeasurementLevel.Interval)
        {
            return MeasurementScale.Interval;
        }

        if (level == MeasurementLevel.Ratio)
        {
            return MeasurementScale.Ratio;
        }

        if (level == MeasurementLevel.Absolute)
        {
            return MeasurementScale.Absolute;
        }

        throw new ArgumentException("Unsupported measurement level.", nameof(measure));
    }

    private static UnitDefinition DurationUnit(Measure measure)
    {
        ArgumentNullException.ThrowIfNull(measure);
        return TryGetDurationUnit(measure, out var unit)
            ? unit
            : throw new ArgumentException("A known duration unit is required.", nameof(measure));
    }

    internal static bool TryGetDurationUnit(Measure measure, [NotNullWhen(true)] out UnitDefinition? unit)
    {
        unit = null;
        return measure.Unit is not null && UnitCode.TryParse(measure.Unit, out var code) &&
            UnitCatalog.Default.TryResolve(QuantityKind.Duration, code, out unit, out _);
    }

    private static VariableDefinition<byte> CheckClarity(Measure measure, VariableDefinition<byte> variable)
    {
        ArgumentNullException.ThrowIfNull(variable);
        var expected = ClarityVariable(measure, variable.Id, variable.Metadata);
        if (!DefinitionCompatibility.Compare(expected, variable).HasSameRepresentation)
        {
            throw new ArgumentException("The definition must match the speech clarity codebook and scale.", nameof(variable));
        }

        return variable;
    }

    private static VariableDefinition<byte> ClarityVariable(Measure measure, DefinitionId id, VariableMetadata? metadata = null)
    {
        return Definition.Categorical<byte>(id, Scale(measure),
        [
            new("unclear", Clarity.Unclear.GetCategory(), "Unclear"),
            new("developing", Clarity.Developing.GetCategory(), "Developing"),
            new("clear", Clarity.Clear.GetCategory(), "Clear"),
        ], metadata);
    }

    private static VariableDefinition<byte> CompletionVariable(Measure measure, DefinitionId id)
    {
        return Definition.Categorical<byte>(id, Scale(measure),
            new("partial", Completion.Partial.GetCategory(), "Partial"),
            new("developing", Completion.Developing.GetCategory(), "Developing"),
            new("complete", Completion.Complete.GetCategory(), "Complete"));
    }

    private static VariableDefinition<byte> FrequencyVariable(Measure measure, DefinitionId id)
    {
        return Definition.Categorical<byte>(id, Scale(measure),
            new("never", Frequency.Never.GetCategory(), "Never"),
            new("emerging", Frequency.Emerging.GetCategory(), "Emerging"),
            new("developing", Frequency.Developing.GetCategory(), "Developing"),
            new("achieved", Frequency.Achieved.GetCategory(), "Achieved"));
    }

    private static VariableDefinition<bool> BinaryVariable(Measure measure, DefinitionId id)
    {
        return Definition.Categorical<bool>(id, Scale(measure), [new("false", false, "False"), new("true", true, "True")]);
    }

    private static VariableDefinition<ulong> CountVariable(Measure measure, DefinitionId id)
    {
        if (Scale(measure) != MeasurementScale.Absolute)
        {
            throw new ArgumentException("An absolute count requires the absolute level.", nameof(measure));
        }

        return Definition.Numeric(id, MeasurementScale.Absolute, new NumericDomain<ulong>(0, Count.MaxCountValue));
    }
}

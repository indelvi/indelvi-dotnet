// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using Axiotypic.Measurements;
using Axiotypic.Values.Units;
using Clarity = Indelvi.Observations.SpeechClarity;
using Completion = Indelvi.Observations.Completeness;
using Frequency = Indelvi.Observations.BehaviorFrequency;
using Truth = Indelvi.Observations.Binary;

namespace Indelvi.Observations;

/// <summary>Creates typed associations for validation by <see cref="MeasureCatalog"/>.</summary>
public static class MeasureBinding
{
    private static readonly ValueCodec<Clarity, byte> s_clarityCodec = new(v => v.GetCategory(), Clarity.FromValue);
    private static readonly ValueCodec<Completion, byte> s_completionCodec = new(v => v.GetCategory(), Completion.FromValue);
    private static readonly ValueCodec<Frequency, byte> s_frequencyCodec = new(v => v.GetCategory(), Frequency.FromValue);
    private static readonly ValueCodec<Truth, bool> s_binaryCodec = new(v => v.ToBoolean(), Truth.FromBoolean);
    private static readonly ValueCodec<Amount, decimal> s_amountCodec = new(v => v.GetAmount(), v => new Amount(v));
    private static readonly ValueCodec<Count, ulong> s_countCodec = new(v => v.GetCount(), v => new Count(v));

    /// <summary>Creates a new binding after checking the rule against the measure and stored representation.</summary>
    public static IMeasureBinding WithAggregation(this IMeasureBinding binding, AggregationRule rule)
    {
        ArgumentNullException.ThrowIfNull(binding);
        ArgumentNullException.ThrowIfNull(rule);
        if (binding is not Binding declaration)
        {
            throw new ArgumentException("Use a binding created by MeasureBinding.", nameof(binding));
        }

        rule.Validate(declaration);
        return declaration.WithAggregation(rule);
    }

    /// <summary>Binds a duration with inclusive bounds from zero through the maximum in the declared unit.</summary>
    public static IMeasureBinding Duration(Measure<Amount> measure, DefinitionId id, string procedureKey, decimal maximum)
    {
        var unit = DurationUnit(measure);
        if (!Amount.IsValidValue(maximum))
        {
            throw new ArgumentException("The maximum must fit the local amount range.", nameof(maximum));
        }

        var variable = Variable.Quantity(id, Scale(measure), unit, new NumericDomain<decimal>(0m, maximum));
        return Plain(measure, variable, procedureKey, s_amountCodec);
    }

    /// <summary>Binds a duration to an existing definition with the same unit, scale and representable bounds.</summary>
    public static IMeasureBinding Duration(Measure<Amount> measure, VariableDefinition<decimal> variable, string procedureKey)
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
    public static IMeasureBinding SpeechClarity(Measure<Clarity> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, ClarityVariable(measure, id), procedureKey, s_clarityCodec);
    }

    /// <summary>Binds a clarity rating to an existing, compatible codebook.</summary>
    public static IMeasureBinding SpeechClarity(Measure<Clarity> measure, VariableDefinition<byte> variable, string procedureKey)
    {
        return Plain(measure, CheckClarity(measure, variable), procedureKey, s_clarityCodec);
    }

    /// <summary>Binds speech clarity for a typed target such as a word.</summary>
    public static IMeasureBinding SpeechClarity<TParam>(Measure<Clarity, TParam> measure, DefinitionId id,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, ClarityVariable(measure, id), procedureKey, target, s_clarityCodec);
    }

    /// <summary>Binds targeted speech clarity to an existing, compatible codebook.</summary>
    public static IMeasureBinding SpeechClarity<TParam>(Measure<Clarity, TParam> measure, VariableDefinition<byte> variable,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, CheckClarity(measure, variable), procedureKey, target, s_clarityCodec);
    }

    /// <summary>Binds a completeness rating.</summary>
    public static IMeasureBinding Completeness(Measure<Completion> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, CompletionVariable(measure, id), procedureKey, s_completionCodec);
    }

    /// <summary>Binds a completeness rating for a typed target.</summary>
    public static IMeasureBinding Completeness<TParam>(Measure<Completion, TParam> measure, DefinitionId id,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, CompletionVariable(measure, id), procedureKey, target, s_completionCodec);
    }

    /// <summary>Binds a frequency rating, including the valid zero response Never.</summary>
    public static IMeasureBinding BehaviorFrequency(Measure<Frequency> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, FrequencyVariable(measure, id), procedureKey, s_frequencyCodec);
    }

    /// <summary>Binds a frequency rating for a typed target.</summary>
    public static IMeasureBinding BehaviorFrequency<TParam>(Measure<Frequency, TParam> measure, DefinitionId id,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, FrequencyVariable(measure, id), procedureKey, target, s_frequencyCodec);
    }

    /// <summary>Binds the false and true answers, in that order for an ordinal measure.</summary>
    public static IMeasureBinding Binary(Measure<Truth> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, BinaryVariable(measure, id), procedureKey, s_binaryCodec);
    }

    /// <summary>Binds the false and true answers for a typed target.</summary>
    public static IMeasureBinding Binary<TParam>(Measure<Truth, TParam> measure, DefinitionId id,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, BinaryVariable(measure, id), procedureKey, target, s_binaryCodec);
    }

    /// <summary>Binds an absolute count within the compact representation's integer range.</summary>
    public static IMeasureBinding AbsoluteCount(Measure<Count> measure, DefinitionId id, string procedureKey)
    {
        return Plain(measure, CountVariable(measure, id), procedureKey, s_countCodec);
    }

    /// <summary>Binds an absolute count for a typed target.</summary>
    public static IMeasureBinding AbsoluteCount<TParam>(Measure<Count, TParam> measure, DefinitionId id,
        string procedureKey, TargetCodec<TParam> target) where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return Targeted(measure, CountVariable(measure, id), procedureKey, target, s_countCodec);
    }

    private static Binding Plain<TValue, TStored>(Measure<TValue> measure, VariableDefinition<TStored> variable,
        string procedureKey, ValueCodec<TValue, TStored> codec)
        where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(procedureKey);
        return new Binding(measure, variable, procedureKey, typeof(Observation<TValue>), null,
            (shape, rule) => new RegisteredMeasure<TValue, TStored>(measure, variable, procedureKey, shape, codec, rule));
    }

    private static Binding Targeted<TValue, TParam, TStored>(Measure<TValue, TParam> measure,
        VariableDefinition<TStored> variable, string procedureKey, TargetCodec<TParam> target,
        ValueCodec<TValue, TStored> codec)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(procedureKey);
        ArgumentNullException.ThrowIfNull(target);
        return new Binding(measure, variable, procedureKey, typeof(Observation<TValue, TParam>), target.Identity,
            (shape, rule) => new RegisteredMeasure<TValue, TParam, TStored>(measure, variable, procedureKey, shape, target, codec, rule));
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
            UnitCatalogue.Default.TryResolve(QuantityKind.Duration, code, out unit, out _);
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
        return Variable.Categorical<byte>(id, Scale(measure),
        [
            new("unclear", Clarity.Unclear.GetCategory(), "Unclear"),
            new("developing", Clarity.Developing.GetCategory(), "Developing"),
            new("clear", Clarity.Clear.GetCategory(), "Clear"),
        ], metadata);
    }

    private static VariableDefinition<byte> CompletionVariable(Measure measure, DefinitionId id)
    {
        return Variable.Categorical<byte>(id, Scale(measure),
            new("partial", Completion.Partial.GetCategory(), "Partial"),
            new("developing", Completion.Developing.GetCategory(), "Developing"),
            new("complete", Completion.Complete.GetCategory(), "Complete"));
    }

    private static VariableDefinition<byte> FrequencyVariable(Measure measure, DefinitionId id)
    {
        return Variable.Categorical<byte>(id, Scale(measure),
            new("never", Frequency.Never.GetCategory(), "Never"),
            new("emerging", Frequency.Emerging.GetCategory(), "Emerging"),
            new("developing", Frequency.Developing.GetCategory(), "Developing"),
            new("achieved", Frequency.Achieved.GetCategory(), "Achieved"));
    }

    private static VariableDefinition<bool> BinaryVariable(Measure measure, DefinitionId id)
    {
        return Variable.Categorical<bool>(id, Scale(measure), [new("false", false, "False"), new("true", true, "True")]);
    }

    private static VariableDefinition<ulong> CountVariable(Measure measure, DefinitionId id)
    {
        if (Scale(measure) != MeasurementScale.Absolute)
        {
            throw new ArgumentException("An absolute count requires the absolute level.", nameof(measure));
        }

        return Variable.Numeric(id, MeasurementScale.Absolute, new NumericDomain<ulong>(0, Count.MaxValue));
    }
}

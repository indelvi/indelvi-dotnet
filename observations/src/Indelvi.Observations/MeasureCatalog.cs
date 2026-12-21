// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using Axiotypic.Measurements;

namespace Indelvi.Observations;

/// <summary>An association between a local measure, a shared variable and a procedure.</summary>
public interface IMeasureBinding
{
    /// <summary>The local measure, including its compact identifier.</summary>
    Measure Measure { get; }

    /// <summary>The exact shared definition, including its revision.</summary>
    IVariableDefinition Variable { get; }

    /// <summary>The protocol and version under which answers are collected.</summary>
    string ProcedureKey { get; }

    /// <summary>The applicable aggregation rule. Existing declarations default to descriptive summaries.</summary>
    AggregationRule Aggregation => AggregationRule.Descriptive;
}

internal sealed class Binding(
    Measure measure, IVariableDefinition variable, string procedureKey,
    Type observationType, object? targetIdentity, Func<ObservationShape, AggregationRule, IExchangeRegistration> register,
    AggregationRule? aggregation = null) : IMeasureBinding
{
    public Measure Measure => measure;
    public IVariableDefinition Variable => variable;
    public string ProcedureKey => procedureKey;
    internal Type ObservationType => observationType;
    internal object? TargetIdentity => targetIdentity;
    public AggregationRule Aggregation { get; } = aggregation ?? AggregationRule.Descriptive;
    internal IExchangeRegistration Register(ObservationShape shape)
    {
        return register(shape, Aggregation);
    }

    internal Binding WithAggregation(AggregationRule rule)
    {
        return new(Measure, Variable, ProcedureKey, ObservationType, TargetIdentity, register, rule);
    }
}

/// <summary>Checks local shapes, identifiers and protocols before issuing typed registrations.</summary>
/// <remarks>Build a new immutable catalog for each configuration revision.</remarks>
public sealed class MeasureCatalog
{
    private readonly Dictionary<MeasureId, IExchangeRegistration> _handles = [];

    internal IEnumerable<IExchangeRegistration> Registrations => _handles.Values;

    private MeasureCatalog(ObservationShapeRegistry shapes, IMeasureBinding[] bindings)
    {
        var entries = new Dictionary<MeasureId, Binding>();
        foreach (var candidate in bindings)
        {
            if (candidate is not Binding binding)
            {
                throw new ArgumentException("Use a non-null binding from MeasureBinding.", nameof(bindings));
            }

            var measure = binding.Measure;
            if (measure.Id != MeasureId.FromUri(measure.Uri))
            {
                throw new ArgumentException("The identifier does not match the measure URI.", nameof(bindings));
            }

            if (entries.TryGetValue(measure.Id, out var existing))
            {
                var comparison = DefinitionCompatibility.Compare(existing.Variable, binding.Variable);
                if (!comparison.HasSameId || !comparison.HasSameRepresentation ||
                    !string.Equals(existing.Measure.Uri.ToString(), measure.Uri.ToString(), StringComparison.Ordinal) ||
                    existing.Measure.IsExtensive != measure.IsExtensive ||
                    existing.ProcedureKey != binding.ProcedureKey ||
                    existing.Aggregation != binding.Aggregation ||
                    existing.ObservationType != binding.ObservationType ||
                    !Equals(existing.TargetIdentity, binding.TargetIdentity))
                {
                    throw new ArgumentException("A measure identifier has conflicting bindings.", nameof(bindings));
                }

                continue;
            }

            var shape = shapes.Shapes.FirstOrDefault(s => s.MeasureDerivedType == measure.GetType()
                && s.ObservationDerivedType == binding.ObservationType) ?? throw new ArgumentException("The registry lacks the closed measure and observation shape.", nameof(shapes));
            entries.Add(measure.Id, binding);
            _handles.Add(measure.Id, binding.Register(shape));
        }

        Variables = VariableCatalogue.Create([.. entries.Values.Select(b => b.Variable)]);
    }

    /// <summary>The shared definitions, indexed by exact key and revision.</summary>
    public VariableCatalogue Variables { get; }

    /// <summary>Validates the entire configuration. Repeating an equivalent binding is harmless.</summary>
    public static MeasureCatalog Create(ObservationShapeRegistry shapes, params IMeasureBinding[] bindings)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(bindings);
        return new MeasureCatalog(shapes, bindings);
    }

    /// <summary>Gets a registered plain measure with the requested wrapper and stored type.</summary>
    public RegisteredMeasure<TValue, TStored> Resolve<TValue, TStored>(MeasureId id)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TStored : notnull
    {
        return TryResolve<TValue, TStored>(id, out var handle, out var issue) ? handle : throw issue.ToException();
    }

    /// <summary>Gets a registered measure with the requested wrapper, parameter and stored type.</summary>
    public RegisteredMeasure<TValue, TParam, TStored> Resolve<TValue, TParam, TStored>(MeasureId id)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter
        where TStored : notnull
    {
        return TryResolve<TValue, TParam, TStored>(id, out var handle, out var issue) ? handle : throw issue.ToException();
    }

    /// <summary>Tries to resolve a plain measure by identifier and closed types.</summary>
    public bool TryResolve<TValue, TStored>(MeasureId id,
        [NotNullWhen(true)] out RegisteredMeasure<TValue, TStored>? handle,
        [NotNullWhen(false)] out AssessmentIssue? issue)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TStored : notnull
    {
        return TryGet(id, out handle, out issue);
    }

    /// <summary>Tries to resolve a parameterized measure by identifier and closed types.</summary>
    public bool TryResolve<TValue, TParam, TStored>(MeasureId id,
        [NotNullWhen(true)] out RegisteredMeasure<TValue, TParam, TStored>? handle,
        [NotNullWhen(false)] out AssessmentIssue? issue)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter
        where TStored : notnull
    {
        return TryGet(id, out handle, out issue);
    }

    private bool TryGet<T>(MeasureId id, [NotNullWhen(true)] out T? handle,
        [NotNullWhen(false)] out AssessmentIssue? issue) where T : class
    {
        var found = _handles.TryGetValue(id, out var entry);
        handle = entry as T;
        issue = handle is not null ? null : found
            ? new AssessmentIssue("ShapeMismatch", "measure", "The requested types do not match the binding.")
            : new AssessmentIssue("UnknownMeasure", "measure", "This measure is absent from the catalog.");
        return handle is not null;
    }
}

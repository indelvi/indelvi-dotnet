// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using Axiotypic.Measurements;

namespace Indelvi.Observations;

/// <summary>Checks local shapes, identifiers and protocols before issuing typed registrations.</summary>
/// <remarks>Build a new immutable catalog for each configuration revision. Resolving a typed measure
/// checks its URI, measurement level, unit and <see cref="Measure.IsExtensive"/> flag against the registration.
/// The name, statement and sequence may differ.</remarks>
public sealed class MeasureCatalog
{
    private readonly Dictionary<MeasureId, IExchangeRegistration> _handles = [];

    internal IEnumerable<IExchangeRegistration> Registrations => _handles.Values;

    private MeasureCatalog(ObservationShapeRegistry shapes, MeasureBinding[] bindings)
    {
        var entries = new Dictionary<MeasureId, MeasureBinding>();
        foreach (var binding in bindings)
        {
            if (binding is null)
            {
                throw new ArgumentException("A binding is null.", nameof(bindings));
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

        Variables = VariableCatalog.Create([.. entries.Values.Select(b => b.Variable)]);
    }

    /// <summary>The shared definitions, indexed by exact key and revision.</summary>
    public VariableCatalog Variables { get; }

    /// <summary>Validates the entire configuration. Repeating an equivalent binding is harmless.</summary>
    /// <exception cref="ArgumentException">A binding is null, its identifier does not match its URI, it conflicts with
    /// another binding, or the registry lacks its shape.</exception>
    public static MeasureCatalog Create(ObservationShapeRegistry shapes, params MeasureBinding[] bindings)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        ArgumentNullException.ThrowIfNull(bindings);
        return new MeasureCatalog(shapes, bindings);
    }

    /// <summary>Gets the registration for a duration after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<Amount, decimal> Resolve(Measure<Amount> measure)
    {
        return ResolveMeasure<RegisteredMeasure<Amount, decimal>>(measure);
    }

    /// <summary>Gets the registration for a frequency rating after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<BehaviorFrequency, byte> Resolve(Measure<BehaviorFrequency> measure)
    {
        return ResolveMeasure<RegisteredMeasure<BehaviorFrequency, byte>>(measure);
    }

    /// <summary>Gets the registration for a binary answer after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<Binary, bool> Resolve(Measure<Binary> measure)
    {
        return ResolveMeasure<RegisteredMeasure<Binary, bool>>(measure);
    }

    /// <summary>Gets the registration for a completeness rating after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<Completeness, byte> Resolve(Measure<Completeness> measure)
    {
        return ResolveMeasure<RegisteredMeasure<Completeness, byte>>(measure);
    }

    /// <summary>Gets the registration for an absolute count after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<Count, ulong> Resolve(Measure<Count> measure)
    {
        return ResolveMeasure<RegisteredMeasure<Count, ulong>>(measure);
    }

    /// <summary>Gets the registration for a speech clarity rating after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<SpeechClarity, byte> Resolve(Measure<SpeechClarity> measure)
    {
        return ResolveMeasure<RegisteredMeasure<SpeechClarity, byte>>(measure);
    }

    /// <summary>Gets the registration for a targeted frequency rating after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<BehaviorFrequency, TParam, byte> Resolve<TParam>(Measure<BehaviorFrequency, TParam> measure)
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return ResolveMeasure<RegisteredMeasure<BehaviorFrequency, TParam, byte>>(measure);
    }

    /// <summary>Gets the registration for a targeted binary answer after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<Binary, TParam, bool> Resolve<TParam>(Measure<Binary, TParam> measure)
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return ResolveMeasure<RegisteredMeasure<Binary, TParam, bool>>(measure);
    }

    /// <summary>Gets the registration for a targeted completeness rating after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<Completeness, TParam, byte> Resolve<TParam>(Measure<Completeness, TParam> measure)
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return ResolveMeasure<RegisteredMeasure<Completeness, TParam, byte>>(measure);
    }

    /// <summary>Gets the registration for a targeted speech clarity rating after checking its definition.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or its shape or definition differs.</exception>
    public RegisteredMeasure<SpeechClarity, TParam, byte> Resolve<TParam>(Measure<SpeechClarity, TParam> measure)
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        return ResolveMeasure<RegisteredMeasure<SpeechClarity, TParam, byte>>(measure);
    }

    private THandle ResolveMeasure<THandle>(Measure measure) where THandle : class, IExchangeRegistration
    {
        ArgumentNullException.ThrowIfNull(measure);
        if (!TryGet<THandle>(measure.Id, out var handle, out var issue))
        {
            throw issue.ToException();
        }

        if (!MeasureBinding.HasSameDefinition(measure, handle.Measure))
        {
            throw new AssessmentIssueException(new(AssessmentIssueCodes.DefinitionConflict, "measure",
                "The local definition differs from the registered measure."));
        }

        return handle;
    }

    /// <summary>Gets a registered plain measure with the requested wrapper and stored type.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or has other types. <c>TryResolve</c> reports the same issue.</exception>
    public RegisteredMeasure<TValue, TStored> Resolve<TValue, TStored>(MeasureId id)
        where TValue : struct, IEquatable<TValue>, IMeasureValue
        where TStored : notnull
    {
        return TryResolve<TValue, TStored>(id, out var handle, out var issue) ? handle : throw issue.ToException();
    }

    /// <summary>Gets a registered measure with the requested wrapper, parameter and stored type.</summary>
    /// <exception cref="AssessmentIssueException">The measure is unknown or has other types. <c>TryResolve</c> reports the same issue.</exception>
    public RegisteredMeasure<TValue, TParam, TStored> Resolve<TValue, TParam, TStored>(MeasureId id)
        where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter
        where TStored : notnull
    {
        return TryResolve<TValue, TParam, TStored>(id, out var handle, out var issue) ? handle : throw issue.ToException();
    }

    /// <summary>Tries to resolve a plain measure by identifier and closed types.</summary>
    public bool TryResolve<TValue, TStored>(MeasureId id,
        [NotNullWhen(true)] out RegisteredMeasure<TValue, TStored>? handle,
        [NotNullWhen(false)] out AssessmentIssue? issue)
        where TValue : struct, IEquatable<TValue>, IMeasureValue
        where TStored : notnull
    {
        return TryGet(id, out handle, out issue);
    }

    /// <summary>Tries to resolve a parameterized measure by identifier and closed types.</summary>
    public bool TryResolve<TValue, TParam, TStored>(MeasureId id,
        [NotNullWhen(true)] out RegisteredMeasure<TValue, TParam, TStored>? handle,
        [NotNullWhen(false)] out AssessmentIssue? issue)
        where TValue : struct, IEquatable<TValue>, IParameterizedMeasureValue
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
            ? new AssessmentIssue(AssessmentIssueCodes.ShapeMismatch, "measure", "The requested types do not match the binding.")
            : new AssessmentIssue(AssessmentIssueCodes.UnknownMeasure, "measure", "This measure is absent from the catalog.");
        return handle is not null;
    }
}

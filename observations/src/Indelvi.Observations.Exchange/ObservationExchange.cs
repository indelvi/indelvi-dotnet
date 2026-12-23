// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using Axiotypic.Measurements;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>Maps present, representable answers between compact and shared observations.</summary>
/// <remarks>Supply the expected scope from a trusted case mapping. Keep the shared row on failure.</remarks>
public static partial class ObservationExchange
{
    /// <summary>Exports a previously recorded answer in its declared storage unit.</summary>
    /// <exception cref="AssessmentIssueException">The answer cannot be exported. <c>TryExport</c> reports the same issue.</exception>
    public static Shared.Observation<TStored> Export<TValue, TStored>(RegisteredMeasure<TValue, TStored> handle,
        Observation<TValue> local, ExchangeScope scope)
        where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
    {
        return TryExport(handle, local, scope, out var result, out var issue) ? result : throw issue.ToException();
    }

    /// <summary>Exports a previously recorded answer with its qualified target key.</summary>
    /// <exception cref="AssessmentIssueException">The answer cannot be exported. <c>TryExport</c> reports the same issue.</exception>
    public static Shared.Observation<TStored> Export<TValue, TParam, TStored>(
        RegisteredMeasure<TValue, TParam, TStored> handle, Observation<TValue, TParam> local, ExchangeScope scope)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        return TryExport(handle, local, scope, out var result, out var issue) ? result : throw issue.ToException();
    }

    /// <summary>Validates a plain answer before exporting its stored value.</summary>
    public static bool TryExport<TValue, TStored>(RegisteredMeasure<TValue, TStored> handle,
        Observation<TValue> local, ExchangeScope scope,
        [NotNullWhen(true)] out Shared.Observation<TStored>? result, [NotNullWhen(false)] out AssessmentIssue? issue)
        where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(local);
        ArgumentNullException.ThrowIfNull(scope);
        return Write(local, handle.Measure.Id, handle.Variable, handle.ProcedureKey, scope, null,
            handle.Codec.Encode(local.Value), out result, out issue);
    }

    /// <summary>Validates the target and answer before exporting a parameterized observation.</summary>
    public static bool TryExport<TValue, TParam, TStored>(RegisteredMeasure<TValue, TParam, TStored> handle,
        Observation<TValue, TParam> local, ExchangeScope scope,
        [NotNullWhen(true)] out Shared.Observation<TStored>? result, [NotNullWhen(false)] out AssessmentIssue? issue)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(local);
        ArgumentNullException.ThrowIfNull(scope);
        if (!handle.Target.TryEncode(local.Parameter, out var key))
        {
            result = null;
            issue = InvalidTarget();
            return false;
        }

        return Write(local, handle.Measure.Id, handle.Variable, handle.ProcedureKey, scope, key,
            handle.Codec.Encode(local.Value), out result, out issue);
    }

    /// <summary>Restores a plain observation without assigning a new identifier or consulting a clock.</summary>
    /// <exception cref="AssessmentIssueException">The shared answer cannot be imported. <c>TryImport</c> reports the same issue.</exception>
    public static ImportedObservation<Observation<TValue>, TStored> Import<TValue, TStored>(
        RegisteredMeasure<TValue, TStored> handle, Shared.Observation<TStored> shared, ExchangeScope expected)
        where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
    {
        return TryImport(handle, shared, expected, out var result, out var issue) ? result : throw issue.ToException();
    }

    /// <summary>Restores a parameterized observation with a reversible, qualified target key.</summary>
    /// <exception cref="AssessmentIssueException">The shared answer cannot be imported. <c>TryImport</c> reports the same issue.</exception>
    public static ImportedObservation<Observation<TValue, TParam>, TStored> Import<TValue, TParam, TStored>(
        RegisteredMeasure<TValue, TParam, TStored> handle, Shared.Observation<TStored> shared, ExchangeScope expected)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        return TryImport(handle, shared, expected, out var result, out var issue) ? result : throw issue.ToException();
    }

    /// <summary>Checks the definition, scope, protocol and compact representation of a plain answer.</summary>
    public static bool TryImport<TValue, TStored>(RegisteredMeasure<TValue, TStored> handle,
        Shared.Observation<TStored> shared, ExchangeScope expected,
        [NotNullWhen(true)] out ImportedObservation<Observation<TValue>, TStored>? result,
        [NotNullWhen(false)] out AssessmentIssue? issue)
        where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        result = null;
        issue = Check(shared, expected, handle.Variable, handle.ProcedureKey, out var id);
        if (issue is not null)
        {
            return false;
        }

        if (shared.Context.TargetKey is not null)
        {
            issue = InvalidTarget();
            return false;
        }

        var local = new Observation<TValue>(id, shared.Context.Effective!.Start, shared.Context.RecordedAt,
            handle.Measure.Id, handle.Codec.Decode(shared.Value));
        result = new(local, shared, handle);
        return true;
    }

    /// <summary>Checks the definition, scope, protocol and target of a parameterized answer.</summary>
    public static bool TryImport<TValue, TParam, TStored>(RegisteredMeasure<TValue, TParam, TStored> handle,
        Shared.Observation<TStored> shared, ExchangeScope expected,
        [NotNullWhen(true)] out ImportedObservation<Observation<TValue, TParam>, TStored>? result,
        [NotNullWhen(false)] out AssessmentIssue? issue)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        result = null;
        issue = Check(shared, expected, handle.Variable, handle.ProcedureKey, out var id);
        if (issue is not null)
        {
            return false;
        }

        if (!handle.Target.TryDecode(shared.Context.TargetKey, out var parameter))
        {
            issue = InvalidTarget();
            return false;
        }

        var local = new Observation<TValue, TParam>(id, shared.Context.Effective!.Start, shared.Context.RecordedAt,
            handle.Measure.Id, parameter, handle.Codec.Decode(shared.Value));
        result = new(local, shared, handle);
        return true;
    }

    /// <summary>Recovers the complete original context using the registration that imported the answer.</summary>
    /// <exception cref="ArgumentException">Another registration imported the answer.</exception>
    public static Shared.Observation<TStored> Export<TValue, TStored>(RegisteredMeasure<TValue, TStored> handle,
        ImportedObservation<Observation<TValue>, TStored> imported)
        where TValue : struct, IEquatable<TValue>, IObservationValue where TStored : notnull
    {
        return Original(handle, imported);
    }

    /// <summary>Recovers the complete original context and target using the importing registration.</summary>
    /// <exception cref="ArgumentException">Another registration imported the answer.</exception>
    public static Shared.Observation<TStored> Export<TValue, TParam, TStored>(RegisteredMeasure<TValue, TParam, TStored> handle,
        ImportedObservation<Observation<TValue, TParam>, TStored> imported)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>, IObservationParameter where TStored : notnull
    {
        return Original(handle, imported);
    }

    private static Shared.Observation<TStored> Original<TLocal, TStored>(object handle,
        ImportedObservation<TLocal, TStored> imported) where TLocal : Observation where TStored : notnull
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(imported);
        if (!ReferenceEquals(handle, imported.Registration))
        {
            throw new ArgumentException("Use the registration that imported the answer.", nameof(handle));
        }

        return imported.Source;
    }

    private static bool Write<T>(Observation local, MeasureId measureId, VariableDefinition<T> variable,
        string procedureKey, ExchangeScope scope, string? target, T value,
        [NotNullWhen(true)] out Shared.Observation<T>? result, [NotNullWhen(false)] out AssessmentIssue? issue)
        where T : notnull
    {
        if (local.MeasureId != measureId)
        {
            result = null;
            issue = new AssessmentIssue(AssessmentIssueCodes.MeasureMismatch, "measure", "The answer belongs to another measure.");
            return false;
        }

        var context = new Shared.ObservationContext(scope.CaseKey, RecordKey(local.Id),
            Shared.EffectiveTime.At(local.Time), scope.SourceKey, target, procedureKey, recordedAt: local.Recorded);
        if (!Shared.Observation.TryRecordStored(variable, context, value, out result, out var validation))
        {
            issue = AssessmentIssue.FromValidation(validation);
            return false;
        }

        issue = null;
        return true;
    }

    private static AssessmentIssue? Check<T>(Shared.Observation<T> shared, ExchangeScope expected,
        VariableDefinition<T> variable, string procedureKey, out ObservationId id) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(expected);
        id = default;
        var match = DefinitionCompatibility.Compare(variable, shared.Definition);
        if (!match.HasSameId || !match.HasSameRepresentation)
        {
            return new(AssessmentIssueCodes.DefinitionConflict, "definition", "The definition or its revision differs from the binding.");
        }

        var context = shared.Context;
        if (!expected.Matches(context))
        {
            return new(AssessmentIssueCodes.ScopeMismatch, "context", "The case or source differs from the expected scope.");
        }

        if (context.ProcedureKey != procedureKey)
        {
            return new(AssessmentIssueCodes.ProcedureMismatch, "context.procedureKey", "The procedure differs from the registered protocol.");
        }

        if (!shared.HasValue)
        {
            return new(AssessmentIssueCodes.MissingResult, "value", "A missing result has no compact observation.");
        }

        if (!long.TryParse(context.RecordKey, NumberStyles.None, CultureInfo.InvariantCulture, out var key)
            || !ObservationId.TryFromInt64(key, out id) || RecordKey(id) != context.RecordKey)
        {
            return new(AssessmentIssueCodes.InvalidRecordKey, "context.recordKey", "Expected a canonical observation identifier.");
        }

        if (context.Effective is not { IsInstant: true } time || time.Start < Observation.MinimumObservationTime
            || time.Start.Ticks % TimeSpan.TicksPerMillisecond != 0)
        {
            return new(AssessmentIssueCodes.UnrepresentableTime, "context.effective", "A supported observation instant in milliseconds is required.");
        }

        // Subtract rather than add, which overflows near the latest representable time.
        if (context.RecordedAt is { } recorded && (recorded.Ticks % TimeSpan.TicksPerMillisecond != 0
            || time.Start - recorded > Observation.RecordedTimeTolerance))
        {
            return new(AssessmentIssueCodes.UnrepresentableTime, "context.recordedAt", "The recording time cannot be represented.");
        }

        return null;
    }

    private static AssessmentIssue InvalidTarget()
    {
        return new(AssessmentIssueCodes.InvalidTarget, "context.targetKey", "The target is absent, unexpected or cannot be represented.");
    }

    private static string RecordKey(ObservationId id)
    {
        return id.ToInt64().ToString(CultureInfo.InvariantCulture);
    }
}

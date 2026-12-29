// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Observations;

namespace Indelvi.Observations.Numerics;

/// <summary>A single attempt or trial group within a case and optional target.</summary>
/// <param name="CaseKey">The case to which the attempt belongs.</param>
/// <param name="TargetKey">The target within the case, or null for a measure without a target.</param>
/// <param name="Attempt">The common name that the attempt map assigns to the source and record keys.</param>
public sealed record AttemptKey(string CaseKey, string? TargetKey, string Attempt);

/// <summary>Explicitly maps two procedures' source and record keys into a common attempt namespace.</summary>
public sealed class AttemptMap
{
    private readonly Func<string, string, string> _left;
    private readonly Func<string, string, string> _right;

    /// <summary>Supplies independent lookup functions taking source key and record key in that order.</summary>
    public AttemptMap(string leftProcedure, string rightProcedure, Func<string, string, string> leftAttempt,
        Func<string, string, string> rightAttempt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(leftProcedure);
        ArgumentException.ThrowIfNullOrWhiteSpace(rightProcedure);
        ArgumentNullException.ThrowIfNull(leftAttempt);
        ArgumentNullException.ThrowIfNull(rightAttempt);
        LeftProcedure = leftProcedure;
        RightProcedure = rightProcedure;
        _left = leftAttempt;
        _right = rightAttempt;
    }

    /// <summary>The left procedure, or the success procedure for paired counts.</summary>
    public string LeftProcedure { get; }

    /// <summary>The right procedure, or the opportunity procedure for paired counts.</summary>
    public string RightProcedure { get; }

    // Reports a failure against the argument of the public method that was called.
    internal AttemptKey Resolve(ObservationContext context, int row, bool left, string cohortArgument, string mappingArgument)
    {
        if (context.SourceKey is not { } source || context.RecordKey is not { } record)
        {
            throw new ArgumentException($"Alignment requires a source and record key at source row {row}.", cohortArgument);
        }

        var attempt = (left ? _left : _right)(source, record);
        if (string.IsNullOrWhiteSpace(attempt))
        {
            throw new ArgumentException($"The mapping names no attempt for source row {row}.", mappingArgument);
        }

        return new(context.CaseKey, context.TargetKey, attempt);
    }
}

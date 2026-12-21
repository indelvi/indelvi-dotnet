// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

/// <summary>Records exact quantities through the existing local observation factories.</summary>
public static class AssessmentRecording
{
    /// <summary>Converts the input to the registered storage unit and records a present answer.</summary>
    /// <exception cref="AssessmentIssueException">The quantity cannot be converted exactly, is outside the domain or has no valid time.</exception>
    public static Observation<Amount> RecordQuantity(RegisteredMeasure<Amount, decimal> handle,
        DecimalQuantity input, TimeProvider clock)
    {
        return TryRecordQuantity(handle, input, clock, out var result, out var issue) ? result : throw issue.ToException();
    }

    /// <summary>Reports conversion, domain and clock failures without creating a local observation.</summary>
    public static bool TryRecordQuantity(RegisteredMeasure<Amount, decimal> handle,
        DecimalQuantity input, TimeProvider clock, [NotNullWhen(true)] out Observation<Amount>? result,
        [NotNullWhen(false)] out AssessmentIssue? issue)
    {
        return TryRecord(handle, input, null, clock, out result, out issue);
    }

    /// <summary>Records an earlier observation, with the recording time supplied by the clock.</summary>
    /// <exception cref="AssessmentIssueException">The quantity cannot be converted exactly, is outside the domain or has no valid time.</exception>
    public static Observation<Amount> RecordQuantity(RegisteredMeasure<Amount, decimal> handle,
        DecimalQuantity input, DateTimeOffset observedAt, TimeProvider clock)
    {
        return TryRecordQuantity(handle, input, observedAt, clock, out var result, out var issue) ? result : throw issue.ToException();
    }

    /// <summary>Checks conversion, bounds and the supplied observation time for an earlier answer.</summary>
    public static bool TryRecordQuantity(RegisteredMeasure<Amount, decimal> handle,
        DecimalQuantity input, DateTimeOffset observedAt, TimeProvider clock,
        [NotNullWhen(true)] out Observation<Amount>? result, [NotNullWhen(false)] out AssessmentIssue? issue)
    {
        return TryRecord(handle, input, observedAt, clock, out result, out issue);
    }

    private static bool TryRecord(RegisteredMeasure<Amount, decimal> handle,
        DecimalQuantity input, DateTimeOffset? observedAt, TimeProvider clock,
        [NotNullWhen(true)] out Observation<Amount>? result, [NotNullWhen(false)] out AssessmentIssue? issue)
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(clock);
        result = null;
        if (!TryConvert(handle, input, out var amount, out issue))
        {
            return false;
        }

        try
        {
            result = observedAt is { } time
                ? Observation.CreateHistorical(handle.Measure, amount, time, clock)
                : handle.Measure.CreateObservation(amount, clock);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            issue = new AssessmentIssue(AssessmentIssueCodes.UnrepresentableTime, "observedAt", "The observation time is outside the recording window.");
            return false;
        }
    }

    internal static bool TryConvert(RegisteredMeasure<Amount, decimal> handle, DecimalQuantity input,
        out Amount amount, [NotNullWhen(false)] out AssessmentIssue? issue)
    {
        ArgumentNullException.ThrowIfNull(input);
        amount = default;
        if (!UnitConverter.TryConvertExact(input, handle.Variable.StorageUnit!, out var converted, out var error))
        {
            issue = new AssessmentIssue(AssessmentIssueCodes.ConversionFailed, "value", "Exact conversion to the storage unit failed.")
            {
                ConversionError = error,
            };
            return false;
        }

        if (!handle.Variable.TryValidate(converted.Amount, out var validation))
        {
            issue = AssessmentIssue.FromValidation(validation);
            return false;
        }

        amount = handle.Codec.Decode(converted.Amount);
        issue = null;
        return true;
    }
}

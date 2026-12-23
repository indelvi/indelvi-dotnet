// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>
/// Compares answers that share a source and record key. Each package that needs this compiles its own copy, for
/// the reason that <c>ObservationValueNumber</c> gives.
/// </summary>
internal static class RecordedAnswer
{
    /// <summary>
    /// Whether one answer is a retransmission of the other. A different value, missing reason or context, such as
    /// a different time or target, makes it a conflicting answer.
    /// </summary>
    public static bool IsSame<T>(Shared.Observation<T> first, Shared.Observation<T> second) where T : notnull
    {
        return first.Definition.Id == second.Definition.Id && first.Context == second.Context && first.Reason == second.Reason
            && (!first.HasValue || EqualityComparer<T>.Default.Equals(first.Value, second.Value));
    }
}

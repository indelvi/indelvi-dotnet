// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Indelvi.Speech.EntityFrameworkCore;

/// <summary>
/// Compares transcriptions in order and copies each list for EF Core change tracking.
/// </summary>
public sealed class SpeechTranscriptionListComparer : ValueComparer<IList<SpeechTranscription>>
{
    /// <summary>
    /// Gets a shared instance of <see cref="SpeechTranscriptionListComparer"/>.
    /// </summary>
    // The inherited Default uses reference equality for lists.
    public static new SpeechTranscriptionListComparer Default { get; } = new();

    /// <summary>
    /// Initializes a new <see cref="SpeechTranscriptionListComparer"/>.
    /// </summary>
    public SpeechTranscriptionListComparer()
        : base(
            (left, right) => left == right || (left != null && right != null && left.SequenceEqual(right)),
            list => list.Aggregate(0, (hash, value) => HashCode.Combine(hash, value)),
            list => list.ToList())
    {
    }
}

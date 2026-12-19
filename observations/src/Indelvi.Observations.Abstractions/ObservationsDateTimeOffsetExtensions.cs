// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Matches the precision of observation timestamps to their JSON representation.
/// </summary>
internal static class ObservationsDateTimeOffsetExtensions
{
    /// <summary>
    /// Returns <paramref name="value"/> without its sub-millisecond component.
    /// </summary>
    /// <param name="value">The value to truncate.</param>
    public static DateTimeOffset TruncateToMillisecond(this DateTimeOffset value)
    {
        return value.AddTicks(-value.Ticks % TimeSpan.TicksPerMillisecond);
    }
}

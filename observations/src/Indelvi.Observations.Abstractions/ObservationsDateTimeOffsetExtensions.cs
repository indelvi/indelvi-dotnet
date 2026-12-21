// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.ComponentModel;

namespace Indelvi.Observations;

/// <summary>
/// Supports published versions of <c>Indelvi.Observations</c>. Do not use it in other code.
/// </summary>
/// <remarks>
/// Versions 0.1.0 and 0.2.0-preview.1 call this method. Without it they fail with
/// <see cref="MissingMethodException"/> once an application restores a later version of this package.
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ObservationsDateTimeOffsetExtensions
{
    /// <summary>
    /// Returns <paramref name="value"/> without its sub-millisecond component.
    /// </summary>
    /// <param name="value">The value to truncate.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static DateTimeOffset TruncateToMillisecond(DateTimeOffset value)
    {
        return value.AddTicks(-value.Ticks % TimeSpan.TicksPerMillisecond);
    }
}

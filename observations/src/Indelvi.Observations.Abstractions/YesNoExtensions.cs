// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Predicate helpers for testing the choice represented by a <see cref="YesNo"/> value.
/// </summary>
public static class YesNoExtensions
{
    /// <summary>Returns <see langword="true"/> when <paramref name="value"/> equals <see cref="YesNo.No"/>.</summary>
    public static bool IsNo(this YesNo value)
    {
        return value == YesNo.No;
    }

    /// <summary>Returns <see langword="true"/> when <paramref name="value"/> equals <see cref="YesNo.Yes"/>.</summary>
    public static bool IsYes(this YesNo value)
    {
        return value == YesNo.Yes;
    }
}

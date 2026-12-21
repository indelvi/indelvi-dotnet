// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="YesNo"/> values to and from <see cref="bool"/> for storage.
/// </summary>
public sealed class YesNoToBooleanConverter : ValueConverter<YesNo, bool>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="YesNoToBooleanConverter"/>.
    /// </summary>
    public static readonly YesNoToBooleanConverter Default = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="YesNoToBooleanConverter"/> class.
    /// </summary>
    public YesNoToBooleanConverter() : base(c => ConvertTo(c), s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a <see cref="YesNo"/> to a <see cref="bool"/> for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    /// <exception cref="InvalidOperationException">The value is uninitialized.</exception>
    public static bool ConvertTo(YesNo value)
    {
        if (value == default)
        {
            throw new InvalidOperationException("Cannot store an uninitialized YesNo.");
        }

        return value.ToBoolean();
    }

    /// <summary>
    /// Converts a stored <see cref="bool"/> back to a <see cref="YesNo"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    public static YesNo ConvertFrom(bool value)
    {
        return YesNo.FromBoolean(value);
    }
}

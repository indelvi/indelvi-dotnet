// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="Count"/> values to and from <see cref="long"/> for storage.
/// </summary>
public sealed class CountToInt64Converter : ValueConverter<Count, long>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="CountToInt64Converter"/>.
    /// </summary>
    public static readonly CountToInt64Converter Default = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="CountToInt64Converter"/> class.
    /// </summary>
    public CountToInt64Converter() : base(c => ConvertTo(c), s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a <see cref="Count"/> to a <see cref="long"/> for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    public static long ConvertTo(Count value)
    {
        return (long)value;
    }

    /// <summary>
    /// Converts a stored <see cref="long"/> back to a <see cref="Count"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    /// <exception cref="InvalidOperationException">The stored value is outside the valid range for <see cref="Count"/>.</exception>
    public static Count ConvertFrom(long value)
    {
        if (Count.TryFromValue(value, out var result))
        {
            return result;
        }

        throw new InvalidOperationException("The stored value is outside the valid range for Count.");
    }
}

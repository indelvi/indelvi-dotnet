// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="Binary"/> values to and from <see cref="bool"/> for storage.
/// </summary>
public sealed class BinaryToBooleanConverter : ValueConverter<Binary, bool>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="BinaryToBooleanConverter"/>.
    /// </summary>
    public static readonly BinaryToBooleanConverter Default = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="BinaryToBooleanConverter"/> class.
    /// </summary>
    public BinaryToBooleanConverter() : base(c => ConvertTo(c), s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a <see cref="Binary"/> to a <see cref="bool"/> for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    public static bool ConvertTo(Binary value)
    {
        return value.ToBoolean();
    }

    /// <summary>
    /// Converts a stored <see cref="bool"/> back to a <see cref="Binary"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    public static Binary ConvertFrom(bool value)
    {
        return Binary.FromBoolean(value);
    }
}

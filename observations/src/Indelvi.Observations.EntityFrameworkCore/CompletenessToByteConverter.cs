// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="Completeness"/> values to and from <see cref="byte"/> for storage.
/// </summary>
public sealed class CompletenessToByteConverter : ValueConverter<Completeness, byte>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="CompletenessToByteConverter"/>.
    /// </summary>
    public static readonly CompletenessToByteConverter Default = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="CompletenessToByteConverter"/> class.
    /// </summary>
    public CompletenessToByteConverter() : base(c => ConvertTo(c), s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a <see cref="Completeness"/> to a <see cref="byte"/> for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    /// <exception cref="InvalidOperationException">The value is uninitialised.</exception>
    public static byte ConvertTo(Completeness value)
    {
        if (value == default)
        {
            throw new InvalidOperationException("Cannot store an uninitialised Completeness.");
        }

        return (byte)value;
    }

    /// <summary>
    /// Converts a stored <see cref="byte"/> back to a <see cref="Completeness"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    /// <exception cref="InvalidOperationException">The stored code is not valid for <see cref="Completeness"/>.</exception>
    public static Completeness ConvertFrom(byte value)
    {
        if (Completeness.TryFromValue(value, out var result))
        {
            return result;
        }

        throw new InvalidOperationException("The stored code is not valid for Completeness.");
    }
}

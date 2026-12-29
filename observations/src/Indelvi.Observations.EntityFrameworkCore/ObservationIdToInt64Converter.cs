// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="ObservationId"/> values to and from <see cref="long"/> for storage.
/// </summary>
public sealed class ObservationIdToInt64Converter : ValueConverter<ObservationId, long>
{
    /// <summary>
    /// The shared converter writes an uninitialized identifier as zero and rejects zero when reading.
    /// Use <see cref="WithZeroSentinel"/> for a compiled model if the database excludes zero.
    /// </summary>
    public static readonly ObservationIdToInt64Converter Default = new();

    /// <summary>
    /// Converts zero to an uninitialized identifier for EF Core compiled models.
    /// Use only when the database excludes zero from this column.
    /// </summary>
    public static ValueConverter<ObservationId, long> WithZeroSentinel { get; } =
        new(id => ConvertTo(id), value => value == 0 ? default : ConvertFrom(value));

    /// <summary>
    /// Initializes a new instance of the <see cref="ObservationIdToInt64Converter"/> class.
    /// </summary>
    public ObservationIdToInt64Converter() : base(c => ConvertTo(c), s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts an <see cref="ObservationId"/> to a <see cref="long"/> for storage.
    /// An uninitialized identifier becomes zero for EF Core model compilation.
    /// </summary>
    /// <remarks><see cref="ConvertFrom"/> rejects zero. Enforce the identifier range in the database.</remarks>
    public static long ConvertTo(ObservationId value)
    {
        return (long)value;
    }

    /// <summary>
    /// Converts a stored <see cref="long"/> back to an <see cref="ObservationId"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">The stored value is outside the valid range for <see cref="ObservationId"/>.</exception>
    public static ObservationId ConvertFrom(long value)
    {
        if (ObservationId.TryFromInt64(value, out var id))
        {
            return id;
        }

        throw new InvalidOperationException("The stored value is outside the valid range for ObservationId.");
    }
}

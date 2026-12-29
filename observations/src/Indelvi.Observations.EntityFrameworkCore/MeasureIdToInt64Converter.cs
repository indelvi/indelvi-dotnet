// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="MeasureId"/> values to and from <see cref="long"/> for storage.
/// </summary>
public sealed class MeasureIdToInt64Converter : ValueConverter<MeasureId, long>
{
    /// <summary>
    /// The shared converter writes an uninitialized identifier as zero and rejects zero when reading.
    /// Use <see cref="WithZeroSentinel"/> for a compiled model if the database excludes zero.
    /// </summary>
    public static readonly MeasureIdToInt64Converter Default = new();

    /// <summary>
    /// Converts zero to an uninitialized identifier for EF Core compiled models.
    /// Use only when the database excludes zero from this column.
    /// </summary>
    public static ValueConverter<MeasureId, long> WithZeroSentinel { get; } =
        new(id => ConvertTo(id), value => value == 0 ? default : ConvertFrom(value));

    /// <summary>
    /// Initializes a new instance of the <see cref="MeasureIdToInt64Converter"/> class.
    /// </summary>
    public MeasureIdToInt64Converter() : base(c => ConvertTo(c), s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a <see cref="MeasureId"/> to a <see cref="long"/> for storage.
    /// An uninitialized identifier becomes zero for EF Core model compilation.
    /// </summary>
    /// <remarks><see cref="ConvertFrom"/> rejects zero. Enforce the identifier range in the database.</remarks>
    public static long ConvertTo(MeasureId value)
    {
        return (long)value;
    }

    /// <summary>
    /// Converts a stored <see cref="long"/> back to a <see cref="MeasureId"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">The stored value is outside the valid range for <see cref="MeasureId"/>.</exception>
    public static MeasureId ConvertFrom(long value)
    {
        if (MeasureId.TryFromInt64(value, out var id))
        {
            return id;
        }

        throw new InvalidOperationException("The stored value is outside the valid range for MeasureId.");
    }
}

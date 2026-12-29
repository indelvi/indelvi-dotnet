// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="Amount"/> values to and from <see cref="decimal"/> for storage.
/// </summary>
/// <remarks>
/// The converter suggests a precision of 28 and a scale of 16. On SQL Server that allows 12 whole digits
/// and 16 fractional digits. For finer values, configure both precision and scale or specify the column type.
/// </remarks>
public sealed class AmountToDecimalConverter : ValueConverter<Amount, decimal>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="AmountToDecimalConverter"/>.
    /// </summary>
    public static readonly AmountToDecimalConverter Default = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="AmountToDecimalConverter"/> class.
    /// </summary>
    /// <remarks>
    /// Without these hints SQL Server uses <c>decimal(18,2)</c>, which rounds the stored value. EF Core warns about
    /// that default for a <see cref="decimal"/> property, but not for a converted one.
    /// </remarks>
    public AmountToDecimalConverter()
        : base(c => ConvertTo(c), s => ConvertFrom(s), new ConverterMappingHints(precision: 28, scale: 16))
    {
    }

    /// <summary>
    /// Converts an <see cref="Amount"/> to a <see cref="decimal"/> for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    public static decimal ConvertTo(Amount value)
    {
        return value.GetAmount();
    }

    /// <summary>
    /// Converts a stored <see cref="decimal"/> back to an <see cref="Amount"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    /// <exception cref="InvalidOperationException">The stored value is outside the valid range for <see cref="Amount"/>.</exception>
    public static Amount ConvertFrom(decimal value)
    {
        if (Amount.TryFromValue(value, out var result))
        {
            return result;
        }

        throw new InvalidOperationException("The stored value is outside the valid range for Amount.");
    }
}

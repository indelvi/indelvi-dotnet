// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="BehaviorFrequency"/> values to and from <see cref="byte"/> for storage.
/// </summary>
public sealed class BehaviorFrequencyToByteConverter : ValueConverter<BehaviorFrequency, byte>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="BehaviorFrequencyToByteConverter"/>.
    /// </summary>
    public static readonly BehaviorFrequencyToByteConverter Default = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="BehaviorFrequencyToByteConverter"/> class.
    /// </summary>
    public BehaviorFrequencyToByteConverter() : base(c => ConvertTo(c), s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a <see cref="BehaviorFrequency"/> to a <see cref="byte"/> for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    public static byte ConvertTo(BehaviorFrequency value)
    {
        return (byte)value;
    }

    /// <summary>
    /// Converts a stored <see cref="byte"/> back to a <see cref="BehaviorFrequency"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    /// <exception cref="InvalidOperationException">The stored code is not valid for <see cref="BehaviorFrequency"/>.</exception>
    public static BehaviorFrequency ConvertFrom(byte value)
    {
        if (BehaviorFrequency.TryFromValue(value, out var result))
        {
            return result;
        }

        throw new InvalidOperationException("The stored code is not valid for BehaviorFrequency.");
    }
}

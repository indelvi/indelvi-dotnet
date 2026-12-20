// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Observations.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="SpeechClarity"/> values to and from <see cref="byte"/> for storage.
/// </summary>
public sealed class SpeechClarityToByteConverter : ValueConverter<SpeechClarity, byte>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="SpeechClarityToByteConverter"/>.
    /// </summary>
    public static readonly SpeechClarityToByteConverter Default = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SpeechClarityToByteConverter"/> class.
    /// </summary>
    public SpeechClarityToByteConverter() : base(c => ConvertTo(c), s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a <see cref="SpeechClarity"/> to a <see cref="byte"/> for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    /// <exception cref="InvalidOperationException">The value is uninitialised.</exception>
    public static byte ConvertTo(SpeechClarity value)
    {
        if (value == default)
        {
            throw new InvalidOperationException("Cannot store an uninitialised SpeechClarity.");
        }

        return (byte)value;
    }

    /// <summary>
    /// Converts a stored <see cref="byte"/> back to a <see cref="SpeechClarity"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core compiled models.</remarks>
    /// <exception cref="InvalidOperationException">The stored code is not valid for <see cref="SpeechClarity"/>.</exception>
    public static SpeechClarity ConvertFrom(byte value)
    {
        if (SpeechClarity.TryFromValue(value, out var result))
        {
            return result;
        }

        throw new InvalidOperationException("The stored code is not valid for SpeechClarity.");
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Speech.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="SpeechSound"/> values to and from their text for storage.
/// </summary>
public sealed class SpeechSoundToStringConverter : ValueConverter<SpeechSound, string>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="SpeechSoundToStringConverter"/>.
    /// </summary>
    public static readonly SpeechSoundToStringConverter Default = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SpeechSoundToStringConverter"/> class.
    /// </summary>
    public SpeechSoundToStringConverter() : base(c => ConvertTo(c), s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a <see cref="SpeechSound"/> to its text for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">The value is <see cref="SpeechSound.Empty"/> or has a symbol
    /// outside <see cref="SpeechSymbol.StrictIpa"/>, so <see cref="ConvertFrom"/> could not read its text.</exception>
    public static string ConvertTo(SpeechSound value)
    {
        if (value.IsEmpty)
        {
            throw new InvalidOperationException("Cannot store an empty SpeechSound.");
        }

        if (!SpeechSymbolSequence.IsValidValue(value.AsCharSpan()))
        {
            throw new InvalidOperationException("Cannot store a SpeechSound with a symbol outside strict IPA.");
        }

        return value.ToStringInvariant();
    }

    /// <summary>
    /// Converts stored text back to a <see cref="SpeechSound"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">The stored text is not a valid <see cref="SpeechSound"/>.</exception>
    public static SpeechSound ConvertFrom(string value)
    {
        if (SpeechSound.TryParse(value, CultureInfo.InvariantCulture, out var sound))
        {
            return sound;
        }

        throw new InvalidOperationException("The stored value is not a valid SpeechSound.");
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Speech.EntityFrameworkCore;

/// <summary>
/// Converts <see cref="SpeechTranscription"/> values to and from their text, including the delimiters, for storage.
/// </summary>
public sealed class SpeechTranscriptionToStringConverter : ValueConverter<SpeechTranscription, string>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="SpeechTranscriptionToStringConverter"/>.
    /// </summary>
    public static readonly SpeechTranscriptionToStringConverter Default = new();

    /// <summary>
    /// Gets a converter that also rejects transcriptions whose initial or final word breaks would be lost.
    /// It reads the same text as <see cref="Default"/>.
    /// </summary>
    public static SpeechTranscriptionToStringConverter Strict { get; } = new(value => ConvertToStrict(value));

    /// <summary>
    /// Initializes a new instance of the <see cref="SpeechTranscriptionToStringConverter"/> class.
    /// </summary>
    public SpeechTranscriptionToStringConverter() : this(value => ConvertTo(value))
    {
    }

    private SpeechTranscriptionToStringConverter(Expression<Func<SpeechTranscription, string>> convertTo)
        : base(convertTo, s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a <see cref="SpeechTranscription"/> to its text for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">The value has a symbol outside
    /// <see cref="SpeechSymbol.StrictIpa"/>, so <see cref="ConvertFrom"/> could not read its text.</exception>
    public static string ConvertTo(SpeechTranscription value)
    {
        EnsureReadable(value);

        return value.ToString();
    }

    /// <summary>
    /// Converts a transcription to its text only if it can be read back unchanged.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">The text cannot be read back unchanged.</exception>
    public static string ConvertToStrict(SpeechTranscription value)
    {
        if (!SpeechStorage.CanRoundTripText(value))
        {
            throw new InvalidOperationException("Cannot store a SpeechTranscription that would not read back unchanged.");
        }

        return value.ToString();
    }

    internal static void EnsureReadable(SpeechTranscription value)
    {
        if (!SpeechStorage.CanRoundTripText(value.Symbols))
        {
            throw new InvalidOperationException("Cannot store a SpeechTranscription with a symbol outside strict IPA.");
        }
    }

    /// <summary>
    /// Converts stored text back to a <see cref="SpeechTranscription"/>.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">The stored text is not a valid
    /// <see cref="SpeechTranscription"/>.</exception>
    public static SpeechTranscription ConvertFrom(string value)
    {
        if (SpeechTranscription.TryParse(value, CultureInfo.InvariantCulture, out var transcription))
        {
            return transcription;
        }

        throw new InvalidOperationException("The stored value is not a valid SpeechTranscription.");
    }
}

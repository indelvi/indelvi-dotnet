// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Indelvi.Speech.EntityFrameworkCore;

/// <summary>
/// Converts lists of <see cref="SpeechTranscription"/> values to and from a JSON array of strings for storage.
/// </summary>
/// <remarks>
/// <para>
/// The array holds phonetic characters as they are, without <c>\u</c> escapes.
/// </para>
/// <para>
/// Use <see cref="SpeechPropertyBuilderExtensions"/> to configure this converter together with
/// <see cref="SpeechTranscriptionListComparer"/> so EF Core saves changes made inside the list.
/// </para>
/// </remarks>
public sealed class SpeechTranscriptionListToJsonStringConverter : ValueConverter<IList<SpeechTranscription>, string>
{
    /// <summary>
    /// Gets a default, shared instance of <see cref="SpeechTranscriptionListToJsonStringConverter"/>.
    /// </summary>
    public static readonly SpeechTranscriptionListToJsonStringConverter Default = new();

    /// <summary>
    /// Gets a converter that also rejects transcriptions whose initial or final word breaks would be lost.
    /// It reads the same JSON as <see cref="Default"/>.
    /// </summary>
    public static SpeechTranscriptionListToJsonStringConverter Strict { get; } = new(value => ConvertToStrict(value));

    /// <summary>
    /// Initializes a new instance of the <see cref="SpeechTranscriptionListToJsonStringConverter"/> class.
    /// </summary>
    public SpeechTranscriptionListToJsonStringConverter() : this(value => ConvertTo(value))
    {
    }

    private SpeechTranscriptionListToJsonStringConverter(Expression<Func<IList<SpeechTranscription>, string>> convertTo)
        : base(convertTo, s => ConvertFrom(s))
    {
    }

    /// <summary>
    /// Converts a list of <see cref="SpeechTranscription"/> values to a JSON array for storage.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">A value has a symbol outside <see cref="SpeechSymbol.StrictIpa"/>
    /// or more than <see cref="SpeechSymbolSequence.MaxJsonLength"/> symbols, so <see cref="ConvertFrom"/> could not
    /// read its text.</exception>
    public static string ConvertTo(IList<SpeechTranscription> value)
    {
        ArgumentNullException.ThrowIfNull(value);

        foreach (var transcription in value)
        {
            SpeechTranscriptionToStringConverter.EnsureReadable(transcription);

            if (transcription.Symbols.Length > SpeechSymbolSequence.MaxJsonLength)
            {
                throw new InvalidOperationException(
                    $"Cannot store a list with a SpeechTranscription of more than {SpeechSymbolSequence.MaxJsonLength} symbols.");
            }
        }

        return JsonSerializer.Serialize(value, SpeechStorageJsonContext.Relaxed.IListSpeechTranscription);
    }

    /// <summary>
    /// Converts a list to a JSON array only if every transcription can be read back unchanged.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">A transcription cannot be read back unchanged.</exception>
    public static string ConvertToStrict(IList<SpeechTranscription> value)
    {
        ArgumentNullException.ThrowIfNull(value);

        foreach (var transcription in value)
        {
            if (!SpeechStorage.CanRoundTripJson(transcription))
            {
                throw new InvalidOperationException("Cannot store a SpeechTranscription that would not read back unchanged.");
            }
        }

        return JsonSerializer.Serialize(value, SpeechStorageJsonContext.Relaxed.IListSpeechTranscription);
    }

    /// <summary>
    /// Converts a stored JSON array back to a list of <see cref="SpeechTranscription"/> values.
    /// </summary>
    /// <remarks>Kept public for EF Core model compilation.</remarks>
    /// <exception cref="InvalidOperationException">The stored text is not a JSON array of valid
    /// <see cref="SpeechTranscription"/> values, or one has more than
    /// <see cref="SpeechSymbolSequence.MaxJsonLength"/> symbols.</exception>
    public static IList<SpeechTranscription> ConvertFrom(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        const string message = "The stored value is not a JSON array of valid SpeechTranscription values.";

        try
        {
            return JsonSerializer.Deserialize(value, SpeechStorageJsonContext.Relaxed.IListSpeechTranscription)
                ?? throw new InvalidOperationException(message);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(message, exception);
        }
    }
}

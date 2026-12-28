// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Axiotypic.Text.Json.Serialization;

namespace Indelvi.Speech.Serialization;

/// <summary>
/// A <see cref="System.Text.Json.Serialization.JsonConverter"/> that serializes
/// <see cref="SpeechSymbolSequence"/> values as JSON strings.
/// </summary>
/// <remarks>
/// A value of more than <see cref="SpeechSymbolSequence.MaxJsonLength"/> symbols is not read or written.
/// </remarks>
public class JsonStringSpeechSymbolSequenceConverter : SpanParsableCharWritingJsonConverter<SpeechSymbolSequence>
{
    /// <summary>
    /// The default <see cref="JsonStringSpeechSymbolSequenceConverter"/> instance.
    /// </summary>
    public static readonly JsonStringSpeechSymbolSequenceConverter Default = new();

    /// <summary>
    /// Gets a converter that reads the same JSON as <see cref="Default"/> and throws <see cref="JsonException"/>
    /// before writing a value that <see cref="SpeechStorage.CanRoundTripJson(SpeechSymbolSequence)"/> rejects.
    /// </summary>
    public static JsonStringSpeechSymbolSequenceConverter Strict { get; } = new StrictConverter();

    /// <summary>
    /// Gets the maximum number of characters to read: two for each of the
    /// <see cref="SpeechSymbolSequence.MaxJsonLength"/> symbols. A longer string is refused, and
    /// the limit also bounds the buffer.
    /// </summary>
    /// <remarks>
    /// The symbol <c>ç</c> can be written as two characters, <c>c</c> and a combining cedilla (U+0327). Every
    /// other character that is read gives at least one symbol.
    /// </remarks>
    protected override int MaxCharCountToRead => 2 * SpeechSymbolSequence.MaxJsonLength;

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(SpeechSymbolSequence value)
    {
        return value.Length;
    }

    /// <inheritdoc/>
    protected override bool TryParse(ReadOnlySpan<char> data, [MaybeNullWhen(false)] out SpeechSymbolSequence value)
    {
        return base.TryParse(data, out value) && value.Length <= SpeechSymbolSequence.MaxJsonLength;
    }

    /// <inheritdoc/>
    /// <exception cref="JsonException"><paramref name="value"/> has more than
    /// <see cref="SpeechSymbolSequence.MaxJsonLength"/> symbols, so it could not be read back.</exception>
    public override void Write(Utf8JsonWriter writer, SpeechSymbolSequence value, JsonSerializerOptions options)
    {
        if (value.Length > SpeechSymbolSequence.MaxJsonLength)
        {
            throw new JsonException(
                $"Could not write {nameof(SpeechSymbolSequence)} value: it has more than {SpeechSymbolSequence.MaxJsonLength} symbols.");
        }

        base.Write(writer, value, options);
    }

    private sealed class StrictConverter : JsonStringSpeechSymbolSequenceConverter
    {
        public override void Write(Utf8JsonWriter writer, SpeechSymbolSequence value, JsonSerializerOptions options)
        {
            if (!SpeechStorage.CanRoundTripJson(value))
            {
                throw new JsonException("Cannot write a SpeechSymbolSequence that would not read back unchanged.");
            }

            base.Write(writer, value, options);
        }
    }
}

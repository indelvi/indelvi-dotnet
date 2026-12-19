// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Axiotypic.Values;
using Axiotypic.Values.Primitives;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// A <see cref="JsonConverter{T}"/> for a <see cref="MeasurementLevel"/> that also reads the
/// names retired when the levels were narrowed to five.
/// </summary>
/// <remarks>
/// <para>
/// It reads the five level names and the eight retired names, each as the level
/// <see cref="MeasurementLevel.TryFromLegacyValue"/> gives. It writes the five names only, so a
/// definition that carried a retired name is written back with the name of the level it read as.
/// </para>
/// <para>
/// A <see cref="MeasurementLevel"/> does not use this converter by default: it reads the five
/// names and no other. A measure applies it to its level, so that an older definition still
/// reads. Apply it to a property with <see cref="JsonConverterAttribute"/> only where a retired
/// name must still be accepted. The level it gives does not say which name was read.
/// </para>
/// </remarks>
public sealed class LegacyMeasurementLevelJsonConverter : JsonConverter<MeasurementLevel>
{
    // A character escaped as a four-digit code takes six bytes and decodes to at least one.
    private const int MaxEscapedByteLength = MeasurementLevel.MaxLegacyValueLength * 6;

    private static readonly JsonUtf8SpanSerializableValueConverter<MeasurementLevel, AsciiString> s_writer = new();

    /// <inheritdoc/>
    public override MeasurementLevel Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is not (JsonTokenType.String or JsonTokenType.PropertyName))
        {
            ThrowCouldNotConvert();
        }

        var valueLength = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;

        if (valueLength > MaxEscapedByteLength)
        {
            ThrowCouldNotConvert();
        }

        Span<byte> buffer = stackalloc byte[MaxEscapedByteLength];
        var bytes = reader.CopyString(buffer);

        if (bytes <= MeasurementLevel.MaxLegacyValueLength
            && AsciiString.TryParse(buffer[..bytes], CultureInfo.InvariantCulture, out var name)
            && (MeasurementLevel.TryFromValue(name, out var level)
                || MeasurementLevel.TryFromLegacyValue(name, out level)))
        {
            return level;
        }

        ThrowCouldNotConvert();
        return default; // unreachable
    }

    /// <inheritdoc/>
    public override MeasurementLevel ReadAsPropertyName(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        return Read(ref reader, typeToConvert, options);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, MeasurementLevel value, JsonSerializerOptions options)
    {
        s_writer.Write(writer, value, options);
    }

    /// <inheritdoc/>
    public override void WriteAsPropertyName(
        Utf8JsonWriter writer,
        [DisallowNull] MeasurementLevel value,
        JsonSerializerOptions options)
    {
        s_writer.WriteAsPropertyName(writer, value, options);
    }

    [DoesNotReturn]
    private static void ThrowCouldNotConvert()
    {
        throw new JsonException($"Could not convert {nameof(MeasurementLevel)} value");
    }
}

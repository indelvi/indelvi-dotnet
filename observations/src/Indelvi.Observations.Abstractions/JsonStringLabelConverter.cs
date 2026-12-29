// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>Reads and writes ASCII labels as JSON strings and dictionary keys.</summary>
/// <typeparam name="TValue">A label whose default value represents an uninitialized label.</typeparam>
/// <remarks>Writing the default value throws <see cref="InvalidOperationException"/>.</remarks>
public sealed class JsonStringLabelConverter<TValue> : JsonConverter<TValue>
    where TValue : struct, IValue<TValue, AsciiString>, IUtf8SpanSerializable<TValue>
{
    private static readonly JsonUtf8SpanSerializableValueConverter<TValue, AsciiString> s_converter = new();

    /// <inheritdoc/>
    public override TValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return s_converter.Read(ref reader, typeToConvert, options);
    }

    /// <inheritdoc/>
    public override TValue ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return s_converter.ReadAsPropertyName(ref reader, typeToConvert, options);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, TValue value, JsonSerializerOptions options)
    {
        EnsureInitialized(value);
        s_converter.Write(writer, value, options);
    }

    /// <inheritdoc/>
    public override void WriteAsPropertyName(Utf8JsonWriter writer, TValue value, JsonSerializerOptions options)
    {
        EnsureInitialized(value);
        s_converter.WriteAsPropertyName(writer, value, options);
    }

    private static void EnsureInitialized(TValue value)
    {
        // The span converter uses the same formatting interface as UTF-8 interpolation.
        if (value.Equals(default))
        {
            throw new InvalidOperationException($"Cannot serialize an uninitialized {typeof(TValue).Name}.");
        }
    }
}

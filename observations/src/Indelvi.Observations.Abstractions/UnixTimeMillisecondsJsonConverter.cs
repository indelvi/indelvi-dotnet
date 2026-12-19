// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// Reads and writes a <see cref="DateTimeOffset"/> as a JSON number of Unix time in milliseconds, the
/// form of an observation's times.
/// </summary>
/// <remarks>
/// The converter is public so that a source-generated JSON context in another assembly can create it.
/// </remarks>
public sealed class UnixTimeMillisecondsJsonConverter : JsonConverter<DateTimeOffset>
{
    private static readonly long s_minMilliseconds = DateTimeOffset.MinValue.ToUnixTimeMilliseconds();
    private static readonly long s_maxMilliseconds = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

    /// <inheritdoc/>
    public override DateTimeOffset Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        var milliseconds = reader.GetInt64();

        // Range-checked first: FromUnixTimeMilliseconds's ArgumentOutOfRangeException would escape
        // request body binding as a 500 rather than a 400.
        if (milliseconds < s_minMilliseconds || milliseconds > s_maxMilliseconds)
        {
            throw new JsonException(
                $"The value is out of range for a {nameof(DateTimeOffset)} in Unix milliseconds.");
        }

        return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
    }

    /// <inheritdoc/>
    public override void Write(
        Utf8JsonWriter writer,
        DateTimeOffset value,
        JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteNumberValue(value.ToUnixTimeMilliseconds());
    }
}

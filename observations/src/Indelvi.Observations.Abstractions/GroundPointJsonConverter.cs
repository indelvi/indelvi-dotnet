// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

/// <summary>
/// A <see cref="JsonConverter{T}"/> for a <see cref="GroundPoint"/>, an object with a <c>latitude</c>, a
/// <c>longitude</c> and an <c>accuracy</c>.
/// </summary>
/// <remarks>
/// It throws <see cref="JsonException"/> for a coordinate that is missing or out of range. Reading a missing
/// coordinate as zero would give a different place. It writes both coordinates even when the options ignore default
/// values. A missing accuracy reads as zero.
/// </remarks>
public sealed class GroundPointJsonConverter : JsonConverter<GroundPoint>
{
    // Keyed by the caller's options, so that names, numbers, duplicates and unknown properties follow them.
    private static readonly ConditionalWeakTable<JsonSerializerOptions, JsonTypeInfo<GroundPointJson>> s_contracts = [];

    /// <inheritdoc/>
    public override GroundPoint Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var (latitude, longitude, accuracy) = JsonSerializer.Deserialize(ref reader, GetContract(options))
            ?? throw new JsonException("A ground point cannot be null.");

        if (!GroundPoint.IsValidLatitude(latitude))
        {
            throw new JsonException("The latitude of a ground point must be from -90 to 90.");
        }

        if (!GroundPoint.IsValidLongitude(longitude))
        {
            throw new JsonException("The longitude of a ground point must be from -180 to 180.");
        }

        return new(latitude, longitude, accuracy);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, GroundPoint value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, new(value.Latitude, value.Longitude, value.Accuracy), GetContract(options));
    }

    private static JsonTypeInfo<GroundPointJson> GetContract(JsonSerializerOptions options)
    {
        return s_contracts.GetValue(options, static source =>
        {
            // A point is a value, so it has no reference to preserve. Its contract is a class, which would get an ID.
            var copy = new JsonSerializerOptions(source)
            {
                TypeInfoResolver = GroundPointJsonContext.Default,
                ReferenceHandler = null,
            };
            return copy.GetTypeInfo<GroundPointJson>();
        });
    }
}

/// <summary>The JSON contract of a <see cref="GroundPoint"/>. The point itself has no setters to mark as required.</summary>
internal sealed record GroundPointJson(
    [property: JsonRequired, JsonPropertyName("latitude"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] double Latitude,
    [property: JsonRequired, JsonPropertyName("longitude"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] double Longitude,
    [property: JsonPropertyName("accuracy")] Length Accuracy = default);

[JsonSerializable(typeof(GroundPointJson))]
internal sealed partial class GroundPointJsonContext : JsonSerializerContext;

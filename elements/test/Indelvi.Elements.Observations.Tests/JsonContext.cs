// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Observations;

namespace Indelvi.Elements;

// As in an application, the package supplies the concrete types of the language shapes.
[JsonSerializable(typeof(IObservation))]
[JsonSerializable(typeof(Measure))]
[JsonSerializable(typeof(Observation))]
[JsonSerializable(typeof(List<Observation>))]
internal sealed partial class JsonContext : JsonSerializerContext;

internal static class LanguageJson
{
    public static IJsonTypeInfoResolver Resolver { get; } =
        JsonTypeInfoResolver.Combine(JsonContext.Default, LanguageObservationShapes.TypeInfoResolver);

    public static JsonSerializerOptions Options { get; } = LanguageObservationShapes.CreateJsonOptions(JsonContext.Default);
}

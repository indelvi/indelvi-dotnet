// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Axiotypic.Values.Units;
using Indelvi.Observations;

if (JsonSerializer.IsReflectionEnabledByDefault)
{
    throw new InvalidOperationException("Expected generated JSON metadata.");
}

var options = ObservationShapeRegistry.Default.CreateJsonOptions(CompactContext.Default);
options.MakeReadOnly();
var type = (JsonTypeInfo<Observation>)options.GetTypeInfo(typeof(Observation));
const string archive = """{"d":2010,"i":42,"t":1733011200000,"m":540188546050,"v":0}""";
if (JsonSerializer.Deserialize(archive, type) is not Observation<Amount> original ||
    JsonSerializer.Serialize(original, type) != archive)
{
    throw new InvalidOperationException("The legacy zero answer did not round-trip.");
}

var practice = new Measure<Amount>(new Uri("https://example.org/practice-v1"),
    MeasurementLevel.Ratio, "Practice", "Duration", unit: "min", isExtensive: true);
var session = new DateTimeOffset(2024, 12, 1, 9, 30, 0, TimeSpan.Zero);
var recorded = Observation.CreateHistorical(practice, new Amount(1.5m), session);
var json = JsonSerializer.Serialize(recorded, type);
if (JsonSerializer.Deserialize(json, type) is not Observation<Amount> copy ||
    copy.Time != session || copy.Value.GetAmount() != 1.5m || JsonSerializer.Serialize(copy, type) != json)
{
    throw new InvalidOperationException("The recorded answer did not round-trip.");
}

var place = new GroundPoint(51.5, 0, Length.Zero);
var placeJson = JsonSerializer.Serialize(place, CompactContext.Default.GroundPoint);
if (JsonSerializer.Deserialize(placeJson, CompactContext.Default.GroundPoint) != place)
{
    throw new InvalidOperationException("The ground point did not round-trip.");
}

[JsonSerializable(typeof(Observation))]
[JsonSerializable(typeof(GroundPoint))]
internal sealed partial class CompactContext : JsonSerializerContext;

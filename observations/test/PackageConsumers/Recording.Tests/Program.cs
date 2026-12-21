// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Axiotypic.Measurements;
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
var binding = MeasureBinding.Duration(practice, new DefinitionId("duration", 1), "timer", 240m);
var handle = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding)
    .Resolve<Amount, decimal>(practice.Id);
var scope = new ExchangeScope("child", "device");
var local = AssessmentRecording.RecordQuantity(handle,
    new DecimalQuantity(90m, KnownUnits.Second), TimeProvider.System);
var shared = ObservationExchange.Export(handle, local, scope);
if (shared.Value != 1.5m || !ObservationExchange.Import(handle, shared, scope).Local.Equals(local) ||
    ObservationExchange.Export(handle, original, scope).Value != 0m)
{
    throw new InvalidOperationException("The measured answer did not survive exchange.");
}

[JsonSerializable(typeof(Observation))]
internal sealed partial class CompactContext : JsonSerializerContext;

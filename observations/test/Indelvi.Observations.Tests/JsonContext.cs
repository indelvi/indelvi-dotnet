// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json.Serialization;

namespace Indelvi.Observations;

[JsonSerializable(typeof(IObservation))]
[JsonSerializable(typeof(IObservation<Binary>))]
[JsonSerializable(typeof(IObservation<Binary, TestParameter>))]
[JsonSerializable(typeof(Measure))]
[JsonSerializable(typeof(Measure<Amount>))]
[JsonSerializable(typeof(Measure<BehaviorFrequency>))]
[JsonSerializable(typeof(Measure<Binary>))]
[JsonSerializable(typeof(Measure<Binary, TestParameter>))]
[JsonSerializable(typeof(Measure<Completeness>))]
[JsonSerializable(typeof(Measure<Count>))]
[JsonSerializable(typeof(Measure<SpeechClarity>))]
[JsonSerializable(typeof(Observation))]
[JsonSerializable(typeof(Observation<Amount>))]
[JsonSerializable(typeof(Observation<BehaviorFrequency>))]
[JsonSerializable(typeof(Observation<Binary>))]
[JsonSerializable(typeof(Observation<Binary, TestParameter>))]
[JsonSerializable(typeof(Observation<Completeness>))]
[JsonSerializable(typeof(Observation<Count>))]
[JsonSerializable(typeof(Observation<SpeechClarity>))]
internal sealed partial class JsonContext : JsonSerializerContext;

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Elements;
using Indelvi.Observations;

internal static class ValueJsonTests
{
    public static void Run()
    {
        var context = ValueContext.Default;
        Check(new WordText("run"), context.WordText, context.WordKeys);
        Check(SignModality.Spoken, context.SignModality, context.ModalityKeys);
        Check(SemanticRelation.AgentAction, context.SemanticRelation, context.RelationKeys);
        Check(SentenceFunction.Declarative, context.SentenceFunction, context.FunctionKeys);
        Check(SentenceStructure.Simple, context.SentenceStructure, context.StructureKeys);
        Check(MeasurementLevel.Ratio, context.MeasurementLevel, context.LevelKeys);
        Check(YesNo.Yes, context.YesNo, context.AnswerKeys);
        Check(YesNoUnsure.Unsure, context.YesNoUnsure, context.UnsureKeys);
    }

    private static void Check<T>(T value, JsonTypeInfo<T> valueInfo, JsonTypeInfo<Dictionary<T, int>> keyInfo)
        where T : struct, IEquatable<T>
    {
        var json = JsonSerializer.Serialize(value, valueInfo);
        if (!value.Equals(JsonSerializer.Deserialize(json, valueInfo)))
        {
            throw new InvalidOperationException($"The {typeof(T).Name} value did not round-trip.");
        }

        var keys = new Dictionary<T, int> { [value] = 1 };
        var restored = JsonSerializer.Deserialize(JsonSerializer.Serialize(keys, keyInfo), keyInfo);
        if (restored is not { Count: 1 } || !restored.TryGetValue(value, out var number) || number != 1)
        {
            throw new InvalidOperationException($"The {typeof(T).Name} key did not round-trip.");
        }

        // Diagnostic text is not a stored value. Generated metadata must reject it on both write paths.
        RejectDefault(default(T), valueInfo);
        RejectDefault(new Dictionary<T, int> { [default] = 1 }, keyInfo);
    }

    private static void RejectDefault<T>(T input, JsonTypeInfo<T> info)
    {
        try
        {
            JsonSerializer.Serialize(input, info);
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException($"Wrote an uninitialized value or key using {typeof(T)}.");
    }
}

[JsonSerializable(typeof(Dictionary<WordText, int>), TypeInfoPropertyName = "WordKeys")]
[JsonSerializable(typeof(Dictionary<SignModality, int>), TypeInfoPropertyName = "ModalityKeys")]
[JsonSerializable(typeof(Dictionary<SemanticRelation, int>), TypeInfoPropertyName = "RelationKeys")]
[JsonSerializable(typeof(Dictionary<SentenceFunction, int>), TypeInfoPropertyName = "FunctionKeys")]
[JsonSerializable(typeof(Dictionary<SentenceStructure, int>), TypeInfoPropertyName = "StructureKeys")]
[JsonSerializable(typeof(Dictionary<MeasurementLevel, int>), TypeInfoPropertyName = "LevelKeys")]
[JsonSerializable(typeof(Dictionary<YesNo, int>), TypeInfoPropertyName = "AnswerKeys")]
[JsonSerializable(typeof(Dictionary<YesNoUnsure, int>), TypeInfoPropertyName = "UnsureKeys")]
internal sealed partial class ValueContext : JsonSerializerContext;

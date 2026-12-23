// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Indelvi.Language;

internal static class AssertJson
{
    public static void Roundtrip<T>(T value, JsonSerializerOptions? options = null)
    {
        AssertSame(value, JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, options), options));
    }

    public static void Roundtrip<T>(T value, JsonTypeInfo<T> typeInfo)
    {
        AssertSame(value, JsonSerializer.Deserialize(JsonSerializer.Serialize(value, typeInfo), typeInfo));
    }

    public static void Roundtrip<T>(T value, JsonSerializerContext context)
    {
        var json = JsonSerializer.Serialize(value, typeof(T), context);
        AssertSame(value, (T?)JsonSerializer.Deserialize(json, typeof(T), context));
    }

    // Equality compares the answers and identifiers, whose data is private and so invisible to
    // Equivalent. Equivalent compares the descriptive properties that a measure's equality ignores.
    private static void AssertSame<T>(T expected, T? actual)
    {
        Assert.Equal(expected, actual);
        Assert.Equivalent(expected, actual, strict: true);
    }
}

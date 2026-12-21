// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indelvi.Observations;

internal static class AssertJson
{
    public static void Roundtrip<T>(T value)
    {
        AssertSame(value, JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value)));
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

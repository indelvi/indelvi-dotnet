// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indelvi.Observations;

internal static class AssertJson
{
    public static void Roundtrip<T>(T value)
    {
        var json = JsonSerializer.Serialize(value);
        Assert.Equivalent(value, JsonSerializer.Deserialize<T>(json), strict: true);
    }

    public static void Roundtrip<T>(T value, JsonSerializerContext context)
    {
        var json = JsonSerializer.Serialize(value, typeof(T), context);
        Assert.Equivalent(value, JsonSerializer.Deserialize(json, typeof(T), context), strict: true);
    }
}

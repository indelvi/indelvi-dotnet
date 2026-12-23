// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Language;

internal static class AssertJson
{
    public static void Roundtrip<T>(T value, JsonSerializerOptions? options = null)
    {
        Assert.Equal(value, JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, options), options));
    }

    /// <summary>
    /// Checks that a dictionary can use the value as its key, and that the JSON property has the expected name.
    /// </summary>
    public static void IsKey<T>(T value, string name)
        where T : notnull
    {
        var json = JsonSerializer.Serialize(new Dictionary<T, bool> { [value] = true });

        Assert.Equal($$"""{"{{name}}":true}""", json);
        Assert.Equal(value, Assert.Single(JsonSerializer.Deserialize<Dictionary<T, bool>>(json)!).Key);
    }
}

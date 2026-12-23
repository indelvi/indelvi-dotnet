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
}

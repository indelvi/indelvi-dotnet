// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Indelvi.Language.Serialization;

namespace Indelvi.Language;

public sealed class JsonStringSignConverterTests
{
    [Fact]
    public void Default_returns_cached_singleton()
    {
        Assert.Same(JsonStringSignConverter.Default, JsonStringSignConverter.Default);
    }

    [Fact]
    public void Serializes_sign_as_json_string()
    {
        var sign = new Sign(SignModality.Spoken, new WordText("run"));
        var json = JsonSerializer.Serialize(sign);
        Assert.Equal("\"spoken:run\"", json);
    }

    [Fact]
    public void Deserializes_sign_from_json_string()
    {
        var sign = JsonSerializer.Deserialize<Sign>("\"written:book\"");
        Assert.Equal(new Sign(SignModality.Written, new WordText("book")), sign);
    }

    [Fact]
    public void Is_unchanged_by_a_json_round_trip()
    {
        var sign = new Sign(SignModality.Gestured, new WordText("more"));
        var json = JsonSerializer.Serialize(sign);
        var actual = JsonSerializer.Deserialize<Sign>(json);
        Assert.Equal(sign, actual);
    }

    [Fact]
    public void Throws_on_malformed_json_string()
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Sign>("\"not-a-sign\""));
    }

    [Fact]
    public void Empty_is_stored_as_an_empty_json_string()
    {
        var json = JsonSerializer.Serialize(Sign.Empty);
        Assert.Equal("\"\"", json);
        var actual = JsonSerializer.Deserialize<Sign>(json);
        Assert.Equal(Sign.Empty, actual);
    }
}

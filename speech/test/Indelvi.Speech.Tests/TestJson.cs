// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Encodings.Web;
using System.Text.Json;

namespace Indelvi.Speech;

internal static class TestJson
{
    /// <summary>
    /// Writes IPA characters as they are. The default options escape every character outside ASCII.
    /// </summary>
    public static JsonSerializerOptions RelaxedEscaping { get; } = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indelvi.Speech.EntityFrameworkCore;

/// <summary>
/// Source-generated JSON metadata for stored columns, so the converters work in trimmed and native AOT applications.
/// </summary>
[JsonSerializable(typeof(IList<SpeechTranscription>))]
internal sealed partial class SpeechStorageJsonContext : JsonSerializerContext
{
    /// <summary>
    /// Writes phonetic characters as they are. The default options escape every character outside ASCII. The relaxed
    /// encoder does not escape HTML characters, but strict IPA and the delimiters have none.
    /// </summary>
    public static SpeechStorageJsonContext Relaxed { get; } = new(
        new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
}

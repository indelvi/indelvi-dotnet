// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Indelvi.Speech.EntityFrameworkCore;

/// <summary>
/// Configures how EF Core stores and tracks speech values.
/// </summary>
public static class SpeechPropertyBuilderExtensions
{
    /// <summary>
    /// Stores transcriptions as a JSON array in a string column using
    /// <see cref="SpeechTranscriptionListToJsonStringConverter.Default"/> and tracks changes to the list.
    /// </summary>
    /// <returns>The same property builder for further configuration.</returns>
    public static PropertyBuilder<IList<SpeechTranscription>> HasSpeechTranscriptionListConversion(
        this PropertyBuilder<IList<SpeechTranscription>> propertyBuilder)
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        return propertyBuilder.HasConversion(
            SpeechTranscriptionListToJsonStringConverter.Default,
            SpeechTranscriptionListComparer.Default);
    }
}

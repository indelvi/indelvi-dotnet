// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Text.Json.Serialization;

namespace Indelvi.Elements.Serialization;

/// <summary>Reads and writes words as JSON strings and dictionary keys.</summary>
/// <remarks>Writing an uninitialized word throws <see cref="InvalidOperationException"/>.</remarks>
public sealed class JsonStringWordTextConverter : SpanParsableCharWritingJsonConverter<WordText>
{
    /// <inheritdoc/>
    protected override int MaxCharCountToRead => WordText.MaxSerializedCharLength;

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(WordText value)
    {
        return value.IsInitialized
            ? WordText.MaxSerializedCharLength
            : throw new InvalidOperationException("Cannot serialize an uninitialized word.");
    }
}

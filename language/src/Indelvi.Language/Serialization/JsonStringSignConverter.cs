// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Primitives.Text.Json.Serialization;

namespace Indelvi.Language.Serialization;

/// <summary>
/// A <see cref="System.Text.Json.Serialization.JsonConverter"/> that reads and
/// writes <see cref="Sign"/> values as JSON strings using
/// <see cref="Sign.TryParse(ReadOnlySpan{char}, IFormatProvider?, out Sign)"/> and
/// <see cref="Sign.TryFormat(Span{char}, out int, ReadOnlySpan{char}, IFormatProvider?)"/>.
/// </summary>
public class JsonStringSignConverter : SpanParsableCharWritingJsonConverter<Sign>
{
    /// <summary>
    /// The default, cached <see cref="JsonStringSignConverter"/> instance.
    /// </summary>
    public static readonly JsonStringSignConverter Default = new();

    /// <inheritdoc/>
    protected override int MaxCharCountToRead => Sign.MaxSerializedCharLength;

    /// <inheritdoc/>
    protected override int GetMaxCharCountToWrite(Sign value)
    {
        return Sign.MaxSerializedCharLength;
    }
}

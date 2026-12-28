// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Elements;

/// <summary>
/// No reader accepts an uninitialized value, so writing one must fail rather than store it.
/// </summary>
public sealed class UninitializedValueTests
{
    [Fact]
    public void WritingAnUninitializedValue_Throws()
    {
        AssertNotWritten<ChecklistItemId>();
        AssertNotWritten<SentenceId>();
        AssertNotWritten<SentenceMeaningId>();
        AssertNotWritten<TranscriptionId>();
        AssertNotWritten<WordId>();
        AssertNotWritten<WordMeaningId>();
        AssertNotWritten<SemanticRelation>();
        AssertNotWritten<SentenceFunction>();
        AssertNotWritten<SentenceStructure>();
        AssertNotWritten<SignModality>();
        AssertNotWritten<WordText>();
    }

    // Entity Framework Core converts the default identifier when it generates a compiled model. The conversion to
    // ulong is the one that the value types share, and it refuses an uninitialized value.
    [Fact]
    public void AnUninitializedIdentifier_ConvertsToZero()
    {
        AssertZero<ChecklistItemId>(
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
        AssertZero<SentenceId>(
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
        AssertZero<SentenceMeaningId>(
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
        AssertZero<TranscriptionId>(
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
        AssertZero<WordId>(
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
        AssertZero<WordMeaningId>(
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
    }

    private static void AssertZero<TId>(
        Func<TId, long> toInt64,
        Func<TId, ulong> toUInt64,
        Func<TId, long> convertToInt64,
        Func<TId, ulong> convertToUInt64)
        where TId : struct
    {
        Assert.Equal(0, toInt64(default));
        Assert.Equal(0ul, toUInt64(default));
        Assert.Equal(0, convertToInt64(default));
        _ = Assert.Throws<InvalidOperationException>(() => convertToUInt64(default));
    }

    private static void AssertNotWritten<T>()
        where T : struct, ISpanFormattable
    {
        _ = Assert.Throws<InvalidOperationException>(() => JsonSerializer.Serialize(default(T)));
        _ = Assert.Throws<InvalidOperationException>(() => default(T).ToString());
        _ = Assert.Throws<InvalidOperationException>(static () =>
        {
            Span<char> buffer = stackalloc char[64];
            return default(T).TryFormat(buffer, out _, default, CultureInfo.InvariantCulture);
        });
    }
}

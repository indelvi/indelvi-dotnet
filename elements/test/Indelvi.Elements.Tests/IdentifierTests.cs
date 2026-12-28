// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Hashing;
using Axiotypic.Values;

namespace Indelvi.Elements;

/// <summary>
/// What the identifier types have in common. The tests of each type cover how its identifiers are derived.
/// </summary>
public sealed class IdentifierTests
{
    // The smallest, one in the middle and the largest.
    private static readonly long[] s_valid = [100000000001, 258089004501, 999999999999];

    private static readonly long[] s_invalid =
        [0, 1, -258089004501, long.MinValue, 100000000000, 1000000000000, long.MaxValue];

    private delegate bool TryFromInt64<TId>(long value, out TId id);

    private delegate bool TryFromUInt64<TId>(ulong value, out TId id);

    [Fact]
    public void ChecklistItemId_ConvertsItsNumber()
    {
        AssertConverts(
            ChecklistItemId.IsValidValue, ChecklistItemId.IsValidValue,
            ChecklistItemId.FromInt64, ChecklistItemId.FromUInt64, ChecklistItemId.TryFromInt64,
            ChecklistItemId.TryFromUInt64,
            static value => (ChecklistItemId)value,
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
    }

    [Fact]
    public void SentenceId_ConvertsItsNumber()
    {
        AssertConverts(
            SentenceId.IsValidValue, SentenceId.IsValidValue,
            SentenceId.FromInt64, SentenceId.FromUInt64, SentenceId.TryFromInt64,
            SentenceId.TryFromUInt64,
            static value => (SentenceId)value,
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
    }

    [Fact]
    public void SentenceMeaningId_ConvertsItsNumber()
    {
        AssertConverts(
            SentenceMeaningId.IsValidValue, SentenceMeaningId.IsValidValue,
            SentenceMeaningId.FromInt64, SentenceMeaningId.FromUInt64, SentenceMeaningId.TryFromInt64,
            SentenceMeaningId.TryFromUInt64,
            static value => (SentenceMeaningId)value,
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
    }

    [Fact]
    public void TranscriptionId_ConvertsItsNumber()
    {
        AssertConverts(
            TranscriptionId.IsValidValue, TranscriptionId.IsValidValue,
            TranscriptionId.FromInt64, TranscriptionId.FromUInt64, TranscriptionId.TryFromInt64,
            TranscriptionId.TryFromUInt64,
            static value => (TranscriptionId)value,
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
    }

    [Fact]
    public void WordId_ConvertsItsNumber()
    {
        AssertConverts(
            WordId.IsValidValue, WordId.IsValidValue,
            WordId.FromInt64, WordId.FromUInt64, WordId.TryFromInt64,
            WordId.TryFromUInt64,
            static value => (WordId)value,
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
    }

    [Fact]
    public void WordMeaningId_ConvertsItsNumber()
    {
        AssertConverts(
            WordMeaningId.IsValidValue, WordMeaningId.IsValidValue,
            WordMeaningId.FromInt64, WordMeaningId.FromUInt64, WordMeaningId.TryFromInt64,
            WordMeaningId.TryFromUInt64,
            static value => (WordMeaningId)value,
            static id => id.ToInt64(), static id => id.ToUInt64(), static id => (long)id, static id => (ulong)id);
    }

    [Fact]
    public void GetRandomId_ReturnsDifferentValidValues()
    {
        AssertRandom(ChecklistItemId.GetRandomId, static id => id.ToUInt64());
        AssertRandom(SentenceId.GetRandomId, static id => id.ToUInt64());
        AssertRandom(SentenceMeaningId.GetRandomId, static id => id.ToUInt64());
        AssertRandom(WordId.GetRandomId, static id => id.ToUInt64());
        AssertRandom(WordMeaningId.GetRandomId, static id => id.ToUInt64());
    }

    // Applications store values computed from this hash, so it must not change. It is the hash of the number, so it
    // is the same for every type.
    [Theory]
    [InlineData(965675051366ul, 17275054204474977410ul)]
    [InlineData(136418130371ul, 7055133559288614479ul)]
    public void GetRepeatableHashCode_IsPinned(ulong value, ulong expected)
    {
        IRepeatableHash64[] ids =
        [
            new ChecklistItemId(value),
            new SentenceId(value),
            new SentenceMeaningId(value),
            new TranscriptionId(value),
            new WordId(value),
            new WordMeaningId(value),
        ];

        Assert.All(ids, id => Assert.Equal(expected, id.GetRepeatableHashCode()));
    }

    private static void AssertConverts<TId>(
        Func<long, bool> isValidInt64,
        Func<ulong, bool> isValidUInt64,
        Func<long, TId> fromInt64,
        Func<ulong, TId> fromUInt64,
        TryFromInt64<TId> tryFromInt64,
        TryFromUInt64<TId> tryFromUInt64,
        Func<long, TId> castFromInt64,
        Func<TId, long> toInt64,
        Func<TId, ulong> toUInt64,
        Func<TId, long> castToInt64,
        Func<TId, ulong> castToUInt64)
        where TId : struct, IEquatableValue<TId, ulong>
    {
        // If two kinds of identifier converted to a number implicitly, C# would compare one with the other.
        Assert.DoesNotContain(typeof(TId).GetMethods(), static method => method.Name == "op_Implicit");

        foreach (var number in s_valid)
        {
            var id = fromInt64(number);
            var json = number.ToString(CultureInfo.InvariantCulture);

            Assert.True(isValidInt64(number));
            Assert.True(isValidUInt64((ulong)number));

            Assert.Equal(id, fromUInt64((ulong)number));
            Assert.Equal(id, castFromInt64(number));
            Assert.True(tryFromInt64(number, out var tried));
            Assert.Equal(id, tried);
            Assert.True(tryFromUInt64((ulong)number, out var triedUnsigned));
            Assert.Equal(id, triedUnsigned);

            Assert.Equal(number, toInt64(id));
            Assert.Equal((ulong)number, toUInt64(id));
            Assert.Equal(number, castToInt64(id));
            Assert.Equal((ulong)number, castToUInt64(id));

            Assert.Equal(json, id.ToString());
            Assert.Equal(json, JsonSerializer.Serialize(id));
            Assert.Equal(id, JsonSerializer.Deserialize<TId>(json));
            AssertJson.IsKey(id, json);
        }

        foreach (var number in s_invalid)
        {
            var unsigned = unchecked((ulong)number);

            Assert.False(isValidInt64(number));
            Assert.False(isValidUInt64(unsigned));
            Assert.False(tryFromInt64(number, out var tried));
            Assert.Equal(default, tried);
            Assert.False(tryFromUInt64(unsigned, out var triedUnsigned));
            Assert.Equal(default, triedUnsigned);

            Assert.Equal("value", Assert.Throws<ArgumentOutOfRangeException>(() => fromInt64(number)).ParamName);
            Assert.Equal("value", Assert.Throws<ArgumentOutOfRangeException>(() => fromUInt64(unsigned)).ParamName);
            Assert.Equal("value", Assert.Throws<ArgumentOutOfRangeException>(() => castFromInt64(number)).ParamName);

            _ = Assert.Throws<JsonException>(
                () => JsonSerializer.Deserialize<TId>(number.ToString(CultureInfo.InvariantCulture)));
        }
    }

    // Two of a thousand random identifiers are equal about once in two million runs, so allow a few.
    private static void AssertRandom<TId>(Func<TId> getRandomId, Func<TId, ulong> toUInt64)
    {
        var numbers = Enumerable.Range(0, 1000).Select(_ => toUInt64(getRandomId())).ToArray();

        Assert.All(numbers, number => Assert.InRange(number, LanguageIds.MinIdValue, LanguageIds.MaxIdValue));
        Assert.InRange(numbers.Distinct().Count(), 990, 1000);
    }
}

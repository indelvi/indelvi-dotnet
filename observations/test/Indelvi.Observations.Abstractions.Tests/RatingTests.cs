// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Values;

namespace Indelvi.Observations;

public abstract class RatingTests<TRating>(params (byte Code, TRating Rating)[] ratings)
    where TRating : struct, IComparableValue<TRating, byte>, IObservationValue
{
    [Fact]
    public void OnlyThePublishedCodesRead()
    {
        for (var code = 0; code <= byte.MaxValue; code++)
        {
            var json = code.ToString(CultureInfo.InvariantCulture);
            var isPublished = Array.Exists(ratings, r => r.Code == code);
            Assert.Equal(isPublished, TRating.IsValidValue((byte)code));

            if (!isPublished)
            {
                _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<TRating>(json));
            }
        }
    }

    [Fact]
    public void DefaultConvertsToZeroOnlyWhenZeroIsAValidRating()
    {
        var rating = default(TRating);
        if (TRating.IsDefaultValid)
        {
            Assert.Equal(0, rating.GetCategory());
            Assert.Equal(0m, rating.ConvertToDecimal());
            Assert.Equal(0d, rating.ConvertToDouble());
        }
        else
        {
            _ = Assert.Throws<InvalidOperationException>(() => rating.GetCategory());
            _ = Assert.Throws<InvalidOperationException>(() => rating.ConvertToDecimal());
            _ = Assert.Throws<InvalidOperationException>(() => rating.ConvertToDouble());
        }
    }

    [Fact]
    public void EachRatingKeepsItsCodeInJson()
    {
        foreach (var (code, rating) in ratings)
        {
            var json = JsonSerializer.Serialize(rating);

            Assert.Equal(code, rating.GetCategory());
            Assert.Equal(code.ToString(CultureInfo.InvariantCulture), json);
            Assert.Equal(rating, JsonSerializer.Deserialize<TRating>(json));
        }
    }
}

public sealed class SpeechClarityTests() : RatingTests<SpeechClarity>(
    (10, SpeechClarity.Unclear), (50, SpeechClarity.Developing), (90, SpeechClarity.Clear));

public sealed class CompletenessTests() : RatingTests<Completeness>(
    (10, Completeness.Partial), (50, Completeness.Developing), (90, Completeness.Complete));

public sealed class BehaviorFrequencyTests() : RatingTests<BehaviorFrequency>(
    (0, BehaviorFrequency.Never), (10, BehaviorFrequency.Emerging),
    (50, BehaviorFrequency.Developing), (90, BehaviorFrequency.Achieved));

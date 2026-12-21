// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Values.Primitives.Hashing;

namespace Indelvi.Observations;

public sealed class ObservationValueTests
{
    // Each value with the result of its own getter and the equivalent number.
    public static TheoryData<IObservationValue, object, double> Values { get; } = new()
    {
        { Binary.False, false, 0 },
        { Binary.True, true, 1 },
        { YesNo.No, false, 0 },
        { YesNo.Yes, true, 1 },
        { BehaviorFrequency.Never, (byte)0, 0 },
        { Completeness.Developing, (byte)50, 50 },
        { SpeechClarity.Clear, (byte)90, 90 },
        { new Count(42), 42UL, 42 },
        { new Amount(123.5m), 123.5m, 123.5 },
        { new SignedRatio(-0.75m), -0.75m, -0.75 },
        { new Proportion(0.25m), 0.25m, 0.25 },
    };

    [Theory]
    [MemberData(nameof(Values))]
    public void OnlyTheGetterForTheValueTypeAnswers(IObservationValue value, object expected, double number)
    {
        ArgumentNullException.ThrowIfNull(value);
        (MeasurementValueType Type, Func<object> Get)[] getters =
        [
            (MeasurementValueType.Binary, () => value.GetBinary()),
            (MeasurementValueType.Category, () => value.GetCategory()),
            (MeasurementValueType.Count, () => value.GetCount()),
            (MeasurementValueType.Amount, () => value.GetAmount()),
            (MeasurementValueType.SignedRatio, () => value.GetSignedRatio()),
            (MeasurementValueType.Proportion, () => value.GetProportion()),
        ];

        foreach (var (type, get) in getters)
        {
            if (type == value.ValueType)
            {
                Assert.Equal(expected, get());
            }
            else
            {
                _ = Assert.Throws<ValueTypeMismatchException>(get);
            }
        }

        Assert.Equal(number, value.ConvertToDouble());
        Assert.Equal((decimal)number, value.ConvertToDecimal());
    }

    [Fact]
    public void TheLargestCountConvertsExactly()
    {
        IObservationValue value = new Count(Count.MaxValue);

        Assert.Equal(9007199254740991d, value.ConvertToDouble());
        Assert.Equal(9007199254740991m, value.ConvertToDecimal());
    }

    [Fact]
    public void ACustomValueImplementsOnlyItsOwnGetter()
    {
        IObservationValue count = new CustomValue(MeasurementValueType.Count);
        IObservationValue undefined = new CustomValue((MeasurementValueType)int.MaxValue);

        Assert.Equal(7, count.ConvertToDouble());
        Assert.Equal(7, count.ConvertToDecimal());
        _ = Assert.Throws<ValueTypeMismatchException>(() => count.GetAmount());
        _ = Assert.Throws<ArgumentOutOfRangeException>("value", () => undefined.ConvertToDouble());
        _ = Assert.Throws<ArgumentOutOfRangeException>("value", () => undefined.ConvertToDecimal());
    }

    private readonly struct CustomValue(MeasurementValueType type) : IObservationValue
    {
        public MeasurementValueType ValueType => type;
        public MeasurementLevel StrongestLevel => MeasurementLevel.Absolute;
        public ulong GetCount()
        {
            return 7;
        }
    }

    [Fact]
    public void ConversionsRejectNull()
    {
        _ = Assert.Throws<ArgumentNullException>("value", () => ((IObservationValue)null!).ConvertToDouble());
        _ = Assert.Throws<ArgumentNullException>("value", () => ((IObservationValue)null!).ConvertToDecimal());
    }

    // Applications can store these hashes. A change here needs a migration.
    [Fact]
    public void RepeatableHashes_KeepTheirPublishedValues()
    {
        (IRepeatableHash64 Value, ulong Hash)[] published =
        [
            (Binary.True, 16226181191752404715),
            (YesNo.Yes, 13519160725476714975),
            (SpeechClarity.Developing, 18128579709034668820),
            (new Count(42), 15395265915043915720),
            (new Amount(123.5m), 6863237266755440031),
            (new SignedRatio(-0.75m), 2070219667084920182),
            (new Proportion(0.25m), 7760126673699597263),
            (new ObservationId(42), 15395265915043915720),
            (new MeasureId(203189995833), 7774612617390348162),
        ];

        Assert.All(published, p => Assert.Equal(p.Hash, p.Value.GetRepeatableHashCode()));
        Assert.Equal(SpeechClarity.Developing.GetRepeatableHashCode(), Completeness.Developing.GetRepeatableHashCode());
        Assert.NotEqual(Binary.True.GetRepeatableHashCode(), Binary.False.GetRepeatableHashCode());
    }

    [Theory]
    [InlineData(typeof(Binary), "\"2\"")]
    [InlineData(typeof(Count), "-1")]
    [InlineData(typeof(Count), "9007199254740992")]
    [InlineData(typeof(Amount), "-0.5")]
    [InlineData(typeof(Amount), "1000000000000")]
    [InlineData(typeof(SignedRatio), "1.01")]
    [InlineData(typeof(YesNo), "\"maybe\"")]
    [InlineData(typeof(ObservationId), "0")]
    [InlineData(typeof(ObservationId), "9007199254740992")]
    [InlineData(typeof(MeasureId), "100000000000")]
    public void OutOfRangeJson_ThrowsJsonException(Type type, string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, type));
    }
}

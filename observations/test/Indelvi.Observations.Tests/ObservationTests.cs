// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Time.Testing;

namespace Indelvi.Observations;

public sealed class ObservationTests
{
    private static readonly ObservationId s_id = ObservationId.FromInt64(3840829473618409);
    private static readonly DateTimeOffset s_time = new(2024, 12, 1, 0, 0, 0, TimeSpan.Zero);

    // The time falls between two milliseconds, so storing it must truncate.
    private static readonly DateTimeOffset s_now = s_time.AddTicks(4567);

    private static Observation<TValue> Stored<TValue>(TValue value)
        where TValue : struct, IEquatable<TValue>, IMeasureValue
    {
        return new Observation<TValue>(s_id, s_time, recorded: null, TestMeasures.BinaryMeasure.Id, value);
    }

    private static Observation<BehaviorFrequency, TestParameter> StoredFor(ulong parameter, BehaviorFrequency value)
    {
        return new Observation<BehaviorFrequency, TestParameter>(
            s_id, s_time, recorded: null, TestMeasures.FrequencyWithParameter.Id, new TestParameter(parameter), value);
    }

    [Fact]
    public void MeasuresAndFactoriesUseTheSuppliedClock()
    {
        var clock = new FakeTimeProvider(s_now);
        var measure = TestMeasures.BinaryMeasure;
        var qualified = TestMeasures.BinaryWithParameter;
        var parameter = new TestParameter(1);
        IMeasure<Binary> plain = measure;
        IMeasure<Binary, TestParameter> typed = qualified;

        Assert.Equal(s_time, measure.CreateObservation(true, clock).Time);
        Assert.Equal(s_time, plain.CreateObservation(true, clock).Time);
        Assert.Equal(s_time, qualified.CreateObservation(parameter, true, clock).Time);
        Assert.Equal(s_time, typed.CreateObservation(parameter, true, clock).Time);
        Assert.Equal(s_time, Observation.Create(measure, true, clock).Time);
        Assert.Equal(s_time, Observation.Create(qualified, parameter, true, clock).Time);
    }

    [Fact]
    public void AnExplicitNullClockIsRejectedByName()
    {
        var measure = TestMeasures.BinaryMeasure;
        var qualified = TestMeasures.BinaryWithParameter;
        var parameter = new TestParameter(1);
        IMeasure<Binary> plain = measure;
        IMeasure<Binary, TestParameter> typed = qualified;

        _ = Assert.Throws<ArgumentNullException>("timeProvider", () => measure.CreateObservation(true, null!));
        _ = Assert.Throws<ArgumentNullException>("timeProvider", () => plain.CreateObservation(true, null!));
        _ = Assert.Throws<ArgumentNullException>("timeProvider", () => qualified.CreateObservation(parameter, true, null!));
        _ = Assert.Throws<ArgumentNullException>("timeProvider", () => typed.CreateObservation(parameter, true, null!));
        _ = Assert.Throws<ArgumentNullException>("timeProvider", () => Observation.Create(measure, true, null!));
        _ = Assert.Throws<ArgumentNullException>("timeProvider", () => Observation.Create(qualified, parameter, true, null!));
        _ = Assert.Throws<ArgumentNullException>("timeProvider", () => Observation.CreateHistorical(measure, true, s_time, null!));
        _ = Assert.Throws<ArgumentNullException>("timeProvider", () =>
            Observation.CreateHistorical(qualified, parameter, true, s_time, null!));
    }

    [Fact]
    public void Create_RejectsClockBeforeMinimum()
    {
        var clock = new FakeTimeProvider(Observation.MinimumObservationTime.AddTicks(-1));

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Observation.Create(TestMeasures.BinaryMeasure, true, clock));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() =>
            Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true, clock));
    }

    [Fact]
    public void Create_AtMinimum_RoundTrips()
    {
        var clock = new FakeTimeProvider(Observation.MinimumObservationTime);
        var observation = Observation.Create(TestMeasures.BinaryMeasure, true, clock);

        Assert.Equal(Observation.MinimumObservationTime, observation.Time);
        AssertJson.Roundtrip(observation, JsonContext.Default);
    }

    [Fact]
    public void Create_RejectsUninitializedRatings()
    {
        var measure = new Measure<SpeechClarity, TestParameter>(
            new Uri("https://example.test/clarity"), MeasurementLevel.Ordinal, "Clarity", "Speaks clearly");

        _ = Assert.Throws<ArgumentException>("value", () =>
            Observation.Create(TestMeasures.CompletenessMeasure, default));
        _ = Assert.Throws<ArgumentException>("value", () =>
            Observation.CreateHistorical(measure, new TestParameter(1), default, Observation.MinimumObservationTime));
    }

    [Fact]
    public void AnUninitializedIdentifier_IsRejectedByName()
    {
        var clock = new FakeTimeProvider(s_now);
        Observation Restore(ObservationId id, MeasureId measureId)
        {
            return new Observation<Binary, TestParameter>(id, s_time, measureId, new TestParameter(1), true, clock);
        }

        _ = Assert.Throws<ArgumentException>("id", () => Restore(default, TestMeasures.BinaryMeasure.Id));
        _ = Assert.Throws<ArgumentException>("measureId", () => Restore(s_id, default));

        var unidentified = new UnidentifiedMeasure();
        _ = Assert.Throws<ArgumentException>("measure", () => Observation.Create(unidentified, true));
        _ = Assert.Throws<ArgumentException>("measure", () => Observation.CreateHistorical(unidentified, true, s_time));
    }

    private sealed class UnidentifiedMeasure : IMeasure<Binary>
    {
        public MeasureId Id => default;
        public Uri Uri => TestMeasures.BinaryMeasure.Uri;
        public MeasurementLevel MeasurementLevel => MeasurementLevel.Nominal;
        public string Name => "Unidentified";
        public string Statement => "Has no identifier";
        public uint Sequence => 0;
        public string? Unit => null;
        public bool IsExtensive => false;

        public IObservation<Binary> CreateObservation(Binary value, TimeProvider timeProvider)
        {
            return Observation.Create(this, value, timeProvider);
        }
    }

    [Fact]
    public void EquatableParametersCanStillBeRecordedInMemory()
    {
        var measure = new Measure<Binary, Guid>(
            new Uri("https://example.test/present"), MeasurementLevel.Nominal, "Present", "Is present");
        var parameter = Guid.NewGuid();
        var observation = measure.CreateObservation(parameter, true);

        Assert.Equal(parameter, observation.Parameter);
        Assert.Equal(Binary.True, observation.Value);
        Assert.False(ObservationShapeRegistry.Default.TryGetShape<Binary, Guid>(out _));
    }

    [Fact]
    public void AParameterWithNoIdentifier_IsRejected()
    {
        var measure = new Measure<Binary, NamedParameter>(
            new Uri("https://example.test/named"), MeasurementLevel.Nominal, "Named", "Names it");

        _ = Assert.Throws<ArgumentException>("parameter", () => Observation.Create(measure, default, true));
        _ = Assert.Throws<ArgumentException>("parameter", () =>
            Observation.CreateHistorical(measure, default, true, Observation.MinimumObservationTime));
        _ = Assert.Throws<ArgumentException>("parameter", () => new Observation<Binary, NamedParameter>(
            s_id, s_time, measure.Id, default, true, new FakeTimeProvider(s_now)));
        _ = Assert.Throws<ArgumentException>("parameter", () =>
            new Observation<Binary, NamedParameter>(measure, new NamedParameter("a"), true, TimeProvider.System)
            {
                Parameter = default,
            });
        _ = Assert.Throws<JsonException>(() => new Observation<Binary, NamedParameter>(
            s_id, s_time, recorded: null, measure.Id, default, true));

        Assert.Equal("a", Observation.Create(measure, new NamedParameter("a"), true).Parameter.Name);
    }

    // The default has no text, so it has no identifier. Zero is a valid identifier for TestParameter.
    private readonly record struct NamedParameter(string Name) : IObservationParameter
    {
        public MeasurementParameterType ParameterType => MeasurementParameterType.Text;

        public ulong GetIntegerId()
        {
            return IObservationParameter.ThrowParameterMismatchException<ulong>();
        }

        public ReadOnlySpan<char> GetTextId()
        {
            return Name;
        }
    }

    [Theory]
    [InlineData(typeof(YesNo))]
    [InlineData(typeof(Proportion))]
    [InlineData(typeof(SignedRatio))]
    public void ValuesWithoutAMeasureTypeFailTheRecordingConstraints(Type value)
    {
        _ = Assert.Throws<ArgumentException>(() => typeof(Measure<>).MakeGenericType(value));
        _ = Assert.Throws<ArgumentException>(() => typeof(Observation<>).MakeGenericType(value));
    }

    [Theory]
    [InlineData(typeof(Count))]
    [InlineData(typeof(Amount))]
    public void CountsAndAmountsFailTheParameterizedRecordingConstraints(Type value)
    {
        _ = Assert.Throws<ArgumentException>(() => typeof(Measure<,>).MakeGenericType(value, typeof(TestParameter)));
        _ = Assert.Throws<ArgumentException>(() => typeof(Observation<,>).MakeGenericType(value, typeof(TestParameter)));
    }

    [Fact]
    public void ImplementingTheValueInterfaceDoesNotRegisterANewDiscriminator()
    {
        var uri = TestMeasures.BinaryMeasure.Uri;
        Assert.False(ObservationShapeRegistry.Default.TryGetShape<CustomAnswer>(out _));
        _ = Assert.Throws<NotSupportedException>(() =>
            new Measure<CustomAnswer>(uri, MeasurementLevel.Nominal, "Answer", "Is present"));
        _ = Assert.Throws<NotSupportedException>(() =>
            new Measure<CustomAnswer, TestParameter>(uri, MeasurementLevel.Nominal, "Answer", "Is present"));
        _ = Assert.Throws<NotSupportedException>(() => Stored(new CustomAnswer(true)));
    }

    private readonly record struct CustomAnswer(bool Answer) : IParameterizedMeasureValue
    {
        public MeasurementValueType ValueType => MeasurementValueType.Binary;

        public MeasurementLevel StrongestLevel => MeasurementLevel.Nominal;

        public bool GetBinary()
        {
            return Answer;
        }
    }

    [Fact]
    public void Create_ValidZeroValues_RoundTrip()
    {
        AssertJson.Roundtrip(Observation.Create(TestMeasures.BinaryMeasure, default), JsonContext.Default);
        AssertJson.Roundtrip(Observation.Create(TestMeasures.BehaviorFrequencyMeasure, default), JsonContext.Default);
        AssertJson.Roundtrip(Observation.Create(TestMeasures.CountMeasure, default), JsonContext.Default);
    }

    [Fact]
    public void Create_Binary()
    {
        var observation = Observation.Create(TestMeasures.BinaryMeasure, true, new FakeTimeProvider(s_now));

        Assert.Equal(Binary.True, observation.Value);
        Assert.Equal(s_time, observation.Time);
        Assert.Null(observation.Recorded);
    }

    [Fact]
    public void Create_Binary_Historic()
    {
        var observation = Observation.CreateHistorical(
            TestMeasures.BinaryMeasure, true, s_now.AddDays(-7), new FakeTimeProvider(s_now));

        Assert.Equal(Binary.True, observation.Value);
        Assert.Equal(s_time, observation.Recorded);
        Assert.Equal(s_time.AddDays(-7), observation.Time);
    }

    [Fact]
    public void SerializeDeserializeBinary()
    {
        var observation = Observation.Create(TestMeasures.BinaryMeasure, true);
        var json = JsonSerializer.Serialize(observation);
        var deserialized = JsonSerializer.Deserialize<Observation<Binary>>(json);
        Assert.Equal(observation, deserialized);
    }

    [Fact]
    public void GetMeasurementHashCode_IgnoresTheAnswerAndItsTime()
    {
        var first = Observation.Create(TestMeasures.BinaryMeasure, true);
        var second = new Observation<Binary>(s_id, s_time, recorded: null, first.MeasureId, false);

        Assert.Equal(first.GetMeasurementHashCode(), second.GetMeasurementHashCode());
        Assert.Equal(first.GetMeasurementHashCode(), first.GetMeasurementHashCode());
        Assert.Equal(
            StoredFor(1, BehaviorFrequency.Achieved).GetMeasurementHashCode(),
            Observation.Create(TestMeasures.FrequencyWithParameter, new TestParameter(1), BehaviorFrequency.Never)
                .GetMeasurementHashCode());
    }

    [Fact]
    public void MeasurementHashMatchesTheComparerWithAndWithoutAParameter()
    {
        var plain = Observation.Create(TestMeasures.BinaryMeasure, true);
        var parameterized = StoredFor(1, BehaviorFrequency.Achieved);
        var comparer = ObservationEqualityComparer.Measurement;

        Assert.Equal(comparer.GetHashCode(plain), plain.GetMeasurementHashCode());
        Assert.Equal(comparer.GetHashCode(parameterized), parameterized.GetMeasurementHashCode());
    }

    [Fact]
    public void GetMeasurementHashCode_DistinguishesByMeasureAndParameter()
    {
        Assert.NotEqual(
            Observation.Create(TestMeasures.BinaryMeasure, true).GetMeasurementHashCode(),
            Observation.Create(TestMeasures.BinaryMeasure2, true).GetMeasurementHashCode());
        Assert.NotEqual(
            StoredFor(1, BehaviorFrequency.Achieved).GetMeasurementHashCode(),
            StoredFor(2, BehaviorFrequency.Achieved).GetMeasurementHashCode());
    }

    public static TheoryData<Observation, int, string> CompactForms { get; } = new()
    {
        { Stored(Binary.True), 101, "\"1\"" },
        { Stored(BehaviorFrequency.Developing), 1001, "50" },
        { Stored(new Count(42)), 2001, "42" },
        { Stored(new Amount(42.123m)), 2010, "42.123" },
        { Stored(SpeechClarity.Developing), 3001, "50" },
        { Stored(Completeness.Developing), 4001, "50" },
    };

    [Theory]
    [MemberData(nameof(CompactForms))]
    public void WritesItsCompactForm(Observation observation, int discriminator, string value)
    {
        ArgumentNullException.ThrowIfNull(observation);
        var fields = $"\"i\":3840829473618409,\"t\":1733011200000,\"m\":203189995833,\"v\":{value}}}";

        Assert.Equal("{" + fields, JsonSerializer.Serialize(observation, observation.GetType(), JsonContext.Default));
        Assert.Equal($"{{\"d\":{discriminator},{fields}", JsonSerializer.Serialize(observation, JsonContext.Default.Observation));
    }

    [Fact]
    public void WritesItsInterfaceForm()
    {
        Assert.Equal(
                                 /*lang=json,strict*/
                                 """{"i":3840829473618409,"m":203189995833,"t":1733011200000,"v":"1"}""",
            JsonSerializer.Serialize(Stored(Binary.True), JsonContext.Default.IObservation));
    }

    public static TheoryData<JsonSerializerOptions> InterfaceOptions { get; } =
    [
        new JsonSerializerOptions(),
        new JsonSerializerOptions { TypeInfoResolver = JsonContext.Default },
        new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault },
        new JsonSerializerOptions { IgnoreReadOnlyProperties = true },
    ];

    [Theory]
    [MemberData(nameof(InterfaceOptions))]
    public void WritesTheSameFormThroughATypedInterface(JsonSerializerOptions options)
    {
        // Zero is the default of both the value and the parameter.
        IObservation<Binary> plain = Observation.CreateHistorical(TestMeasures.BinaryMeasure, Binary.False, s_time.AddDays(-7));
        IObservation<Binary, TestParameter> targeted = Observation.CreateHistorical(
            TestMeasures.BinaryWithParameter, new TestParameter(0), Binary.False, s_time.AddDays(-7));

        AssertSameForm<IObservation<Binary>, Observation<Binary>>(plain, ["i", "m", "t", "r", "v"]);
        AssertSameForm<IObservation<Binary, TestParameter>, Observation<Binary, TestParameter>>(
            targeted, ["i", "m", "t", "r", "v", "p"]);

        void AssertSameForm<TInterface, TObservation>(TInterface observation, string[] names)
            where TInterface : IObservation
        {
            var json = JsonSerializer.Serialize(observation, options);

            using var document = JsonDocument.Parse(json);
            Assert.Equal(names, document.RootElement.EnumerateObject().Select(static property => property.Name));
            Assert.Equal(json, JsonSerializer.Serialize<IObservation>(observation, options));
            Assert.Equal<object?>(observation, JsonSerializer.Deserialize<TObservation>(json));
        }
    }

    [Fact]
    public void WritesEveryFieldWhenTheOptionsIgnoreReadOnlyProperties()
    {
        var options = new JsonSerializerOptions { IgnoreReadOnlyProperties = true };
        var observation = Stored(Binary.True);

        Assert.Equal(JsonSerializer.Serialize(observation), JsonSerializer.Serialize(observation, options));
        Assert.Equal(
            JsonSerializer.Serialize<Measure>(TestMeasures.AmountMeasure),
            JsonSerializer.Serialize<Measure>(TestMeasures.AmountMeasure, options));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void JsonInterfaceToConcreteRoundtrip(bool historical)
    {
        var now = new DateTimeOffset(2025, 3, 2, 12, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);
        var local = now.AddDays(-7).ToOffset(TimeSpan.FromHours(5.5));
        var observation = historical
            ? Observation.CreateHistorical(TestMeasures.BinaryMeasure, Binary.True, local, clock)
            : Observation.Create(TestMeasures.BinaryMeasure, Binary.True, clock);

        // Act
        var json = JsonSerializer.Serialize(observation, JsonContext.Default.IObservation);
        var deserialized = JsonSerializer.Deserialize(json, JsonContext.Default.ObservationBinary);

        Assert.NotNull(deserialized);
        Assert.Equal(historical, json.Contains("\"r\"", StringComparison.Ordinal));
        Assert.Equal(historical ? now : null, deserialized.Recorded);
        Assert.Equal(observation, deserialized);
        Assert.Equal(observation.GetRepeatableHashCode(), deserialized.GetRepeatableHashCode());
    }

    [Fact]
    public void RepeatableHash_EquivalentOffsetsAndDecimalScales_AreEqual()
    {
        var time = new DateTimeOffset(2025, 3, 2, 12, 0, 0, TimeSpan.Zero);
        var id = ObservationId.GetRandomId();
        var measureId = TestMeasures.AmountMeasure.Id;
        var utc = new Observation<Amount>(id, time, time.AddDays(1), measureId, new Amount(0.5m));
        var local = new Observation<Amount>(id, time.ToOffset(TimeSpan.FromHours(1)),
            time.AddDays(1).ToOffset(TimeSpan.FromHours(-5)), measureId, new Amount(0.50m));

        Assert.Equal(utc, local);
        Assert.Equal(utc.GetRepeatableHashCode(), local.GetRepeatableHashCode());
        Assert.Equal(TimeSpan.Zero, local.Time.Offset);
        Assert.Equal(TimeSpan.Zero, local.Recorded!.Value.Offset);
    }

    [Fact]
    public void RepeatableHash_DistinguishesByValueAndParameter()
    {
        Assert.NotEqual(Stored(Binary.True).GetRepeatableHashCode(), Stored(Binary.False).GetRepeatableHashCode());

        var original = StoredFor(1, BehaviorFrequency.Achieved).GetRepeatableHashCode();
        Assert.Equal(original, StoredFor(1, BehaviorFrequency.Achieved).GetRepeatableHashCode());
        Assert.NotEqual(original, StoredFor(1, BehaviorFrequency.Developing).GetRepeatableHashCode());
        Assert.NotEqual(original, StoredFor(2, BehaviorFrequency.Achieved).GetRepeatableHashCode());
    }

    // Applications can store these hashes, so a change is a breaking change that needs a migration. Version
    // 0.3.0-preview.1 changed them with Axiotypic 0.19.0, which combines hash codes in order.
    [Fact]
    public void RepeatableHash_KeepsItsPublishedValues()
    {
        var recorded = new Observation<Binary>(s_id, s_time, s_time.AddDays(1), TestMeasures.BinaryMeasure.Id, true);

        Assert.Equal(893238937637224939UL, Stored(Binary.True).GetRepeatableHashCode());
        Assert.Equal(1477193758774002804UL, recorded.GetRepeatableHashCode());
        Assert.Equal(15763413994460480280UL, StoredFor(1, BehaviorFrequency.Achieved).GetRepeatableHashCode());
    }

    [Fact]
    public void Equality_DistinguishesByValueAndParameter()
    {
        var original = StoredFor(1, BehaviorFrequency.Achieved);
        var same = StoredFor(1, BehaviorFrequency.Achieved);
        var other = StoredFor(2, BehaviorFrequency.Achieved);

        Assert.Equal(original, same);
        Assert.Equal(original.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(original, StoredFor(1, BehaviorFrequency.Developing));
        Assert.NotEqual(original, other);

        // Unequal observations may legally collide. Including the parameter spreads them.
        Assert.NotEqual(original.GetHashCode(), other.GetHashCode());
    }

    [Fact]
    public void ConvertingTheValue_DoesNotAllocate()
    {
        var amount = Stored(new Amount(1.5m));
        var rating = StoredFor(1, BehaviorFrequency.Developing);
        double Total()
        {
            return amount.ConvertValueToDouble() + (double)amount.ConvertValueToDecimal()
            + rating.ConvertValueToDouble() + (double)rating.ConvertValueToDecimal();
        }

        Assert.Equal(103, Total());
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            _ = Total();
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void Equality_IsSymmetricWithACustomObservation()
    {
        Observation answer = Stored(Binary.True);
        Observation custom = new CustomObservation(s_id, s_time, TestMeasures.BinaryMeasure.Id);

        Assert.False(answer.Equals(custom));
        Assert.False(custom.Equals(answer));
        Assert.True(custom.Equals(new CustomObservation(s_id, s_time, TestMeasures.BinaryMeasure.Id)));
    }

    // The offset is in ticks. The tolerance of 60 seconds includes its upper bound.
    [Theory]
    [InlineData(0, true)]
    [InlineData(60 * TimeSpan.TicksPerSecond, true)]
    [InlineData((60 * TimeSpan.TicksPerSecond) + 1, false)]
    public void ClockTolerance_IncludesItsUpperBound(long offset, bool accepted)
    {
        var clock = new FakeTimeProvider(s_time);
        var time = s_time.AddTicks(offset);
        var parameter = new TestParameter(1);
        Func<Observation>[] attempts =
        [
            () => Observation.CreateHistorical(TestMeasures.BinaryMeasure, true, time, clock),
            () => Observation.CreateHistorical(TestMeasures.BinaryWithParameter, parameter, true, time, clock),
            () => new Observation<Binary, TestParameter>(s_id, time, TestMeasures.BinaryWithParameter.Id, parameter, true, clock),
        ];

        foreach (var attempt in attempts)
        {
            if (accepted)
            {
                Assert.Equal(time, attempt().Time);
            }
            else
            {
                _ = Assert.Throws<ArgumentOutOfRangeException>("time", attempt);
            }
        }
    }

    [Fact]
    public void ObservationTime_AcceptsItsMinimumAndNoEarlier()
    {
        var clock = new FakeTimeProvider(s_time);
        var minimum = Observation.MinimumObservationTime;

        Assert.Equal(minimum, Observation.CreateHistorical(TestMeasures.BinaryMeasure, true, minimum, clock).Time);
        _ = Assert.Throws<ArgumentOutOfRangeException>("time", () =>
            Observation.CreateHistorical(TestMeasures.BinaryMeasure, true, minimum.AddTicks(-1), clock));
    }

    [Fact]
    public void ClockTolerance_AppliesToTheRecordingTime()
    {
        var clock = new FakeTimeProvider(s_time.AddDays(1));
        Observation At(int seconds)
        {
            return new Observation<Binary, TestParameter>(s_id, s_time.AddSeconds(seconds), s_time,
            TestMeasures.BinaryWithParameter.Id, new TestParameter(1), true, clock);
        }

        Assert.Equal(s_time.AddSeconds(60), At(60).Time);
        _ = Assert.Throws<ArgumentOutOfRangeException>("time", () => At(61));
    }

    // Observations keep whole milliseconds, so a smaller excess is lost before the comparison.
    [Fact]
    public void ClockTolerance_IgnoresLessThanAMillisecond()
    {
        var restored = new Observation<Binary, TestParameter>(s_id, s_time.AddSeconds(60).AddTicks(9999), s_time,
            TestMeasures.BinaryWithParameter.Id, new TestParameter(1), true, new FakeTimeProvider(s_time.AddDays(1)));

        Assert.Equal(s_time.AddSeconds(60), restored.Time);
    }

    [Fact]
    public void RecordingTime_CanBeTheLatestRepresentableTime()
    {
        var restored = new Observation<Binary, TestParameter>(s_id, s_time, DateTimeOffset.MaxValue,
            TestMeasures.BinaryWithParameter.Id, new TestParameter(1), true, new FakeTimeProvider(s_time));

        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(253402300799999), restored.Recorded);
    }

    private sealed class CustomObservation(ObservationId id, DateTimeOffset time, MeasureId measure)
        : Observation(id, time, null, measure, new FakeTimeProvider(time))
    {
        public override double ConvertValueToDouble()
        {
            return 0;
        }

        public override decimal ConvertValueToDecimal()
        {
            return 0;
        }

        protected override object GetValueCore()
        {
            return false;
        }

        protected override object? GetParameterCore()
        {
            return null;
        }
    }

    [Fact]
    public void Equals_TimeDiffers_NotEqual()
    {
        var first = new Observation<Binary>(s_id, s_time, null, TestMeasures.BinaryMeasure.Id, true);
        var second = new Observation<Binary>(s_id, s_time.AddMilliseconds(1), null, TestMeasures.BinaryMeasure.Id, true);

        Assert.NotEqual(first, second);
        Assert.NotEqual(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first.GetRepeatableHashCode(), second.GetRepeatableHashCode());
    }

    [Fact]
    public void Equals_RecordedDiffers_NotEqual()
    {
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);
        var time = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

        var obs1 = new Observation<Binary>(
            id,
            time,
            time,
            TestMeasures.BinaryMeasure.Id,
            true);
        var obs2 = new Observation<Binary>(
            id,
            time,
            time.AddMinutes(1),
            TestMeasures.BinaryMeasure.Id,
            true);

        Assert.NotEqual(obs1, obs2);
        Assert.NotEqual(obs1.GetHashCode(), obs2.GetHashCode());
        Assert.NotEqual(obs1.GetRepeatableHashCode(), obs2.GetRepeatableHashCode());
    }

    [Fact]
    public void Deserialize_TimeFarInFutureOfMachineClock_Succeeds()
    {
        // Simulates a sender whose clock is ahead of the receiver (or future-dated payload).
        // The JsonConstructor path must not validate `time` against the receiver's wall-clock.
        var future = DateTimeOffset.UtcNow.AddHours(2);
        var id = ObservationId.GetRandomId();
        var json = $$"""{"i":{{id}},"t":{{future.ToUnixTimeMilliseconds()}},"m":{{TestMeasures.BinaryMeasure.Id}},"v":"1"}""";

        var observation = JsonSerializer.Deserialize(json, JsonContext.Default.ObservationBinary);

        Assert.NotNull(observation);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(future.ToUnixTimeMilliseconds()), observation.Time);
    }

    [Fact]
    public void Deserialize_TimeBeforeMinimum_Throws()
    {
        // Floor (MinimumObservationTime = 2000-01-01) must still be enforced.
        var tooEarly = new DateTimeOffset(1999, 12, 31, 23, 59, 59, TimeSpan.Zero);
        var id = ObservationId.GetRandomId();
        var json = $$"""{"i":{{id}},"t":{{tooEarly.ToUnixTimeMilliseconds()}},"m":{{TestMeasures.BinaryMeasure.Id}},"v":"1"}""";

        _ = Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize(json, JsonContext.Default.ObservationBinary));
    }

    [Theory]
    [InlineData(/*lang=json,strict*/ """{"t":946684800000,"m":203189995833,"v":"1"}""")]
    [InlineData(/*lang=json,strict*/ """{"i":0,"t":946684800000,"m":203189995833,"v":"1"}""")]
    [InlineData(/*lang=json,strict*/ """{"i":1,"t":946684800000,"v":"1"}""")]
    [InlineData(/*lang=json,strict*/ """{"i":1,"t":946684800000,"m":0,"v":"1"}""")]
    [InlineData(/*lang=json,strict*/ """{"i":1,"t":946684860001,"r":946684800000,"m":203189995833,"v":"1"}""")]
    [InlineData(/*lang=json,strict*/ """{"i":1,"m":203189995833,"v":"1"}""")]
    public void Deserialize_InvalidObservation_ThrowsJsonException(string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, JsonContext.Default.ObservationBinary));
    }

    [Theory]
    [InlineData(/*lang=json,strict*/ """{"i":1,"t":946684800000,"m":203189995833,"p":{"Value":1}}""")]
    [InlineData(/*lang=json,strict*/ """{"i":1,"t":946684800000,"m":203189995833,"p":{"Value":1},"v":0}""")]
    public void Deserialize_InvalidRating_ThrowsJsonException(string json)
    {
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize(json, JsonContext.Default.ObservationCompleteness));
        _ = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Observation<SpeechClarity, TestParameter>>(json));
    }

    [Theory]
    [InlineData(946684860000, 946684800000)]
    [InlineData(253402300799999, 253402300799999)]
    public void Deserialize_ValidRecordingTimeBoundaries_Succeed(long time, long recorded)
    {
        var json = $$"""{"d":101,"i":1,"t":{{time}},"r":{{recorded}},"m":203189995833,"v":"1"}""";

        var observation = JsonSerializer.Deserialize(json, JsonContext.Default.Observation);

        Assert.NotNull(observation);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(recorded), observation.Recorded);
    }

    [Fact]
    public void New_WithTime_ShouldTruncateToMilliseconds()
    {
        var observation = new Observation<Binary>(
            s_id, s_now, s_now.AddMilliseconds(123), TestMeasures.BinaryMeasure.Id, true);

        Assert.Equal(s_time, observation.Time);
        Assert.Equal(s_time.AddMilliseconds(123), observation.Recorded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_default_shapes_roundtrip_through_the_generated_context(bool historical)
    {
        var tp = new FakeTimeProvider(new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero));
        var madeAt = tp.GetUtcNow().AddDays(-3);

        Observation Create<T>(Measure<T> measure, T value) where T : struct, IEquatable<T>, IMeasureValue
        {
            return historical
                ? Observation.CreateHistorical(measure, value, madeAt, tp)
                : Observation.Create(measure, value, tp);
        }

        Observation[] observations =
        [
            Create(TestMeasures.BinaryMeasure, Binary.True),
            Create(TestMeasures.BehaviorFrequencyMeasure, BehaviorFrequency.Developing),
            Create(TestMeasures.CountMeasure, (Count)42uL),
            Create(TestMeasures.AmountMeasure, (Amount)42.123m),
            Create(TestMeasures.SpeechClarityMeasure, SpeechClarity.Clear),
            Create(TestMeasures.CompletenessMeasure, Completeness.Developing),
        ];

        foreach (var observation in observations)
        {
            Assert.Equal(historical, observation.Recorded.HasValue);
            var json = JsonSerializer.Serialize(observation, JsonContext.Default.Observation);
            var restored = JsonSerializer.Deserialize(json, JsonContext.Default.Observation);
            Assert.IsType(observation.GetType(), restored);
            Assert.Equal(observation, restored);
        }
    }
}

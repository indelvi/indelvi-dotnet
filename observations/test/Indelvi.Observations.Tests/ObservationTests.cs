// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Microsoft.Extensions.Time.Testing;

namespace Indelvi.Observations;

public sealed class ObservationTests
{
    [Fact]
    public void Create_Binary()
    {
        var tp = new FakeTimeProvider();
        var now = DateTimeOffset.Now;
        tp.SetUtcNow(now);
        var observation = Observation.Create(TestMeasures.BinaryMeasure, true, tp);
        Assert.True(observation.Value);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(now.ToUnixTimeMilliseconds()), observation.Time);
    }

    [Fact]
    public void Create_Binary_Historic()
    {
        var tp = new FakeTimeProvider();
        var now = DateTimeOffset.Now;
        tp.SetUtcNow(now);
        var observation = Observation.CreateHistorical(
            TestMeasures.BinaryMeasure,
            true,
            now.AddDays(-7),
            tp);
        Assert.True(observation.Value);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(now.ToUnixTimeMilliseconds()), observation.Recorded);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(now.ToUnixTimeMilliseconds()).AddDays(-7), observation.Time);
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
    public void GetMeasurementHashCode_ShouldReturnMeasurementHashCode()
    {
        // Arrange
        var observation = Observation.Create(TestMeasures.BinaryMeasure, true);
        var expected = HashCode.Combine(observation.MeasureId);

        // Act
        var hashCode = observation.GetMeasurementHashCode();

        // Assert
        Assert.Equal(expected, hashCode);
        Assert.Equal(expected, observation.GetMeasurementHashCode());
    }

    [Fact]
    public void GetMeasurementHashCode_WithParam_ShouldReturnMeasurementAndParamHashCode()
    {
        // Arrange
        var obs = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var expected = HashCode.Combine(HashCode.Combine(obs.MeasureId), obs.Parameter);

        // Act
        var parameterHashCode = obs.GetMeasurementHashCode();

        // Assert
        Assert.Equal(expected, parameterHashCode);
        Assert.Equal(expected, obs.GetMeasurementHashCode());
    }

    [Fact]
    public void GetMeasurementHashCode_ShouldDistinguishByParam()
    {
        // Arrange
        var obs1 = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var obs2 = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(2), true);

        // Act
        var obs1HashCode = obs1.GetMeasurementHashCode();
        var obs2HashCode = obs2.GetMeasurementHashCode();

        // Assert
        Assert.NotEqual(obs1HashCode, obs2HashCode);
    }

    [Fact]
    public void JsonSmokeTest_Abstract()
    {
        // Arrange
        const string expected = """{"d":101,"i":3840829473618409,"t":1733011200000,"m":203189995833,"v":"1"}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var observation = new Observation<Binary>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            true,
            timeProvider);

        // Act
        var json = JsonSerializer.Serialize(observation, JsonContext.Default.Observation);

        // Assert
        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonSmokeTest_Concrete()
    {
        // Arrange
        const string expected = """{"i":3840829473618409,"t":1733011200000,"m":203189995833,"v":"1"}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var observation = new Observation<Binary>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            true,
            timeProvider);

        // Act
        var json = JsonSerializer.Serialize(observation, JsonContext.Default.ObservationBinary);

        // Assert
        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonSmokeTest_Interface()
    {
        // Arrange
        const string expected = """{"i":3840829473618409,"m":203189995833,"t":1733011200000,"v":"1"}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var observation = new Observation<Binary>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            true,
            timeProvider);

        // Act
        var json = JsonSerializer.Serialize(observation, JsonContext.Default.IObservation);

        // Assert
        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonInterfaceToConcreteRoundtrip()
    {
        // Arrange
        var observation = Observation.Create(TestMeasures.BinaryMeasure, Binary.True);

        // Act
        var json = JsonSerializer.Serialize(observation, JsonContext.Default.IObservation);
        var deserialized = JsonSerializer.Deserialize(json, JsonContext.Default.ObservationBinary);

        // Assert
        Assert.Equal(observation, deserialized);
    }

    [Fact]
    public void RepeatableHash_Value_DistinguishesByValue()
    {
        var tp = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var obs1 = new Observation<Binary>(id, tp.GetUtcNow(), TestMeasures.BinaryMeasure.Id, Binary.True, tp);
        var obs2 = new Observation<Binary>(id, tp.GetUtcNow(), TestMeasures.BinaryMeasure.Id, Binary.False, tp);

        Assert.NotEqual(obs1.GetRepeatableHashCode(), obs2.GetRepeatableHashCode());
    }

    [Fact]
    public void RepeatableHash_ValueParam_DistinguishesByValue()
    {
        // Regression: Observation<TValue, TParam>.GetRepeatableHashCode previously hashed
        // Parameter but not Value, so two observations differing only by Value collided.
        var tp = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var obs1 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(1), BehaviorFrequency.Achieved, tp);
        var obs2 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(1), BehaviorFrequency.Developing, tp);

        Assert.NotEqual(obs1.GetRepeatableHashCode(), obs2.GetRepeatableHashCode());
    }

    [Fact]
    public void RepeatableHash_ValueParam_DistinguishesByParameter()
    {
        var tp = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var obs1 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(1), BehaviorFrequency.Achieved, tp);
        var obs2 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(2), BehaviorFrequency.Achieved, tp);

        Assert.NotEqual(obs1.GetRepeatableHashCode(), obs2.GetRepeatableHashCode());
    }

    [Fact]
    public void RepeatableHash_ValueParam_StableAcrossInstances()
    {
        var tp = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var obs1 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(1), BehaviorFrequency.Achieved, tp);
        var obs2 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(1), BehaviorFrequency.Achieved, tp);

        Assert.Equal(obs1.GetRepeatableHashCode(), obs2.GetRepeatableHashCode());
    }

    [Fact]
    public void GetHashCode_ValueParam_DistinguishesByParameter()
    {
        // Regression: Observation<TValue, TParam>.GetHashCode previously combined Value
        // with the base hash but ignored Parameter, causing all observations that differed
        // only by Parameter to share a hash. Unequal values may legally collide, but including
        // Parameter improves the hash's distribution.
        var tp = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var obs1 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(1), BehaviorFrequency.Achieved, tp);
        var obs2 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(2), BehaviorFrequency.Achieved, tp);

        Assert.NotEqual(obs1, obs2);
        Assert.NotEqual(obs1.GetHashCode(), obs2.GetHashCode());
    }

    [Fact]
    public void GetHashCode_ValueParam_StableAcrossEqualInstances()
    {
        var tp = new FakeTimeProvider(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var obs1 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(1), BehaviorFrequency.Achieved, tp);
        var obs2 = new Observation<BehaviorFrequency, TestParameter>(
            id, tp.GetUtcNow(), TestMeasures.FrequencyWithParameter.Id,
            new TestParameter(1), BehaviorFrequency.Achieved, tp);

        Assert.Equal(obs1, obs2);
        Assert.Equal(obs1.GetHashCode(), obs2.GetHashCode());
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

        _ = Assert.ThrowsAny<Exception>(() =>
            JsonSerializer.Deserialize(json, JsonContext.Default.ObservationBinary));
    }

    [Fact]
    public void New_WithTime_ShouldTruncateToMilliseconds()
    {
        // Arrange
        var time = DateTimeOffset.Now;
        var recorded = time.AddMilliseconds(123);

        // Act
        var observation = new Observation<Binary>(
            ObservationId.GetRandomId(),
            time,
            recorded,
            TestMeasures.BinaryMeasure.Id,
            true);

        // Assert
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(time.ToUnixTimeMilliseconds()), observation.Time);
        Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(recorded.ToUnixTimeMilliseconds()), observation.Recorded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_default_shapes_roundtrip_through_the_generated_context(bool historical)
    {
        var tp = new FakeTimeProvider(new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero));
        var madeAt = tp.GetUtcNow().AddDays(-3);

        Observation Create<T>(Measure<T> measure, T value) where T : struct, IEquatable<T>, IObservationValue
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
            Assert.Equivalent(observation, restored, strict: true);
        }
    }

    [Fact]
    public void JsonSmokeTest_Concrete_BehaviorFrequency()
    {
        const string expected = """{"i":3840829473618409,"t":1733011200000,"m":203189995833,"v":50}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var observation = new Observation<BehaviorFrequency>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            BehaviorFrequency.Developing,
            timeProvider);

        var json = JsonSerializer.Serialize(observation, JsonContext.Default.ObservationBehaviorFrequency);

        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonSmokeTest_Concrete_SpeechClarity()
    {
        const string expected = """{"i":3840829473618409,"t":1733011200000,"m":203189995833,"v":50}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var observation = new Observation<SpeechClarity>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            SpeechClarity.Developing,
            timeProvider);

        var json = JsonSerializer.Serialize(observation, JsonContext.Default.ObservationSpeechClarity);

        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonSmokeTest_Concrete_Completeness()
    {
        const string expected = """{"i":3840829473618409,"t":1733011200000,"m":203189995833,"v":50}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        var observation = new Observation<Completeness>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            Completeness.Developing,
            timeProvider);

        var json = JsonSerializer.Serialize(observation, JsonContext.Default.ObservationCompleteness);

        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonSmokeTest_Abstract_BehaviorFrequency()
    {
        const string expected = """{"d":1001,"i":3840829473618409,"t":1733011200000,"m":203189995833,"v":50}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        Observation observation = new Observation<BehaviorFrequency>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            BehaviorFrequency.Developing,
            timeProvider);

        var json = JsonSerializer.Serialize(observation, JsonContext.Default.Observation);

        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonSmokeTest_Abstract_SpeechClarity()
    {
        const string expected = """{"d":3001,"i":3840829473618409,"t":1733011200000,"m":203189995833,"v":50}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        Observation observation = new Observation<SpeechClarity>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            SpeechClarity.Developing,
            timeProvider);

        var json = JsonSerializer.Serialize(observation, JsonContext.Default.Observation);

        Assert.Equal(expected, json);
    }

    [Fact]
    public void JsonSmokeTest_Abstract_Completeness()
    {
        const string expected = """{"d":4001,"i":3840829473618409,"t":1733011200000,"m":203189995833,"v":50}""";

        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2024, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var id = ObservationId.Parse("3840829473618409", CultureInfo.InvariantCulture);

        Observation observation = new Observation<Completeness>(
            id,
            timeProvider.GetUtcNow(),
            TestMeasures.BinaryMeasure.Id,
            Completeness.Developing,
            timeProvider);

        var json = JsonSerializer.Serialize(observation, JsonContext.Default.Observation);

        Assert.Equal(expected, json);
    }
}

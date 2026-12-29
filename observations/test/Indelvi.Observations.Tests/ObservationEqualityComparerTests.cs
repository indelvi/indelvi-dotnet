// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

public sealed class ObservationEqualityComparerTests
{
    [Fact]
    public void Measurement_SameMeasurement_AreEqual()
    {
        var cmp = ObservationEqualityComparer.Measurement;

        var a = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var b = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), false);

        Assert.True(cmp.Equals(a, b));
        Assert.Equal(cmp.GetHashCode(a), cmp.GetHashCode(b));
    }

    [Fact]
    public void Measurement_DifferentMeasureId_NotEqual()
    {
        var cmp = ObservationEqualityComparer.Measurement;

        var a = Observation.Create(TestMeasures.BinaryMeasure, true);
        var b = Observation.Create(TestMeasures.BinaryMeasure2, true);

        Assert.False(cmp.Equals(a, b));
    }

    [Fact]
    public void Measurement_SameMeasureIdDifferentParameter_NotEqual()
    {
        var cmp = ObservationEqualityComparer.Measurement;

        var a = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var b = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(2), true);

        Assert.False(cmp.Equals(a, b));
    }

    [Fact]
    public void Measurement_BothNull_AreEqual()
    {
        // Regression: IEqualityComparer<T>.Equals(null, null)
        // must return true. Many BCL consumers (HashSet, Dictionary, LINQ
        // Distinct, etc.) depend on that contract.
        var cmp = ObservationEqualityComparer.Measurement;

        Assert.True(cmp.Equals(null, null));
    }

    [Fact]
    public void Measurement_FirstNullSecondNonNull_NotEqual()
    {
        var cmp = ObservationEqualityComparer.Measurement;
        var obs = Observation.Create(TestMeasures.BinaryMeasure, true);

        Assert.False(cmp.Equals(null, obs));
    }

    [Fact]
    public void Measurement_FirstNonNullSecondNull_NotEqual()
    {
        var cmp = ObservationEqualityComparer.Measurement;
        var obs = Observation.Create(TestMeasures.BinaryMeasure, true);

        Assert.False(cmp.Equals(obs, null));
    }

    private sealed record CollidingParameter(int Number)
    {
        public override int GetHashCode()
        {
            return 0;
        }
    }

    [Fact]
    public void Measurement_HashCollisionWithDifferentIdentity_NotEqual()
    {
        var comparer = ObservationEqualityComparer.Measurement;
        var first = new TestObservation(TestMeasures.BinaryWithParameter.Id, new CollidingParameter(1));
        var second = first with { Parameter = new CollidingParameter(2) };

        Assert.Equal(comparer.GetHashCode(first), comparer.GetHashCode(second));
        Assert.False(comparer.Equals(first, second));
        var set = new HashSet<IObservation>(comparer) { first };
        Assert.True(set.Add(second));
    }

    [Fact]
    public void Measurement_GroupsAnswersAcrossIdentifiersAndTimes()
    {
        var measure = TestMeasures.BinaryMeasure.Id;
        var time = Observation.MinimumObservationTime;
        var first = new Observation<Binary>(new ObservationId(1), time, null, measure, true);
        var second = new Observation<Binary>(new ObservationId(2), time.AddDays(1), time.AddDays(2), measure, false);
        var typed = ObservationEqualityComparer<Observation<Binary>>.Measurement;
        var comparer = ObservationEqualityComparer.Measurement;

        Assert.NotEqual(first, second);
        Assert.True(typed.Equals(first, second));
        Assert.True(comparer.Equals(first, second));
        Assert.Equal(typed.GetHashCode(first), comparer.GetHashCode(second));
        var answers = new Dictionary<Observation<Binary>, bool>(typed) { [first] = true };
        Assert.True(answers.ContainsKey(second));
    }

    [Fact]
    public void Measurement_DifferentImplementations_ShareHashAndSetEntry()
    {
        var original = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var other = new TestObservation(original.MeasureId, original.Parameter);
        var comparer = ObservationEqualityComparer.Measurement;

        Assert.True(comparer.Equals(original, other));
        Assert.True(comparer.Equals(other, original));
        Assert.Equal(comparer.GetHashCode(original), comparer.GetHashCode(other));
        var set = new HashSet<IObservation>(comparer) { original };
        Assert.False(set.Add(other));
        Assert.True(set.Add(other with { Parameter = new TestParameter(2) }));

        var plain = Observation.Create(TestMeasures.BinaryMeasure, true);
        var plainOther = new TestObservation(plain.MeasureId, Parameter: null);
        Assert.True(comparer.Equals(plain, plainOther));
        Assert.Equal(comparer.GetHashCode(plain), comparer.GetHashCode(plainOther));
    }

    [Fact]
    public void Measurement_IgnoresTheTypeOfTheValue()
    {
        var id = TestMeasures.BinaryWithParameter.Id;
        var time = Observation.MinimumObservationTime;
        var binary = new Observation<Binary, TestParameter>(new ObservationId(1), time, null, id, new TestParameter(1), true);
        var rated = new Observation<BehaviorFrequency, TestParameter>(new ObservationId(2), time, null, id,
            new TestParameter(1), BehaviorFrequency.Never);
        var plain = new Observation<Binary>(new ObservationId(3), time, null, id, true);
        var comparer = ObservationEqualityComparer.Measurement;

        Assert.True(comparer.Equals(binary, rated));
        Assert.Equal(comparer.GetHashCode(binary), comparer.GetHashCode(rated));
        Assert.False(comparer.Equals(binary, plain));
        Assert.False(comparer.Equals(plain, binary));
    }

    [Fact]
    public void Measurement_DoesNotAllocateForAParameter()
    {
        var comparer = ObservationEqualityComparer.Measurement;
        var first = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var second = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), false);
        _ = comparer.Equals(first, second) && comparer.GetHashCode(first) == 0;

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = comparer.Equals(first, second) && comparer.GetHashCode(first) == 0;

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}

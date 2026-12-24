// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

public sealed class ObservationComparerTests
{
    [Fact]
    public void Measurement_NullsSortFirst()
    {
        var cmp = ObservationComparer.Measurement;
        var obs = Observation.Create(TestMeasures.BinaryMeasure, true);

        Assert.Equal(0, cmp.Compare(null, null));
        Assert.Equal(-1, cmp.Compare(null, obs));
        Assert.Equal(1, cmp.Compare(obs, null));
    }

    [Fact]
    public void Measurement_OrdersByMeasureId()
    {
        var cmp = ObservationComparer.Measurement;

        var smaller = Observation.Create(TestMeasures.BinaryMeasure, true);
        var larger = Observation.Create(TestMeasures.BinaryMeasure2, true);

        Assert.True(cmp.Compare(smaller, larger) < 0);
        Assert.True(cmp.Compare(larger, smaller) > 0);
        Assert.Equal(0, cmp.Compare(smaller, smaller));
    }

    [Fact]
    public void Measurement_SameMeasureDifferentParameter_NotEqual()
    {
        var cmp = ObservationComparer.Measurement;

        var a = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var b = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(2), true);

        // Regression: two observations with the same MeasureId but
        // different parameters must not compare as equal (previously they could,
        // when their measurement hash codes collided).
        Assert.NotEqual(0, cmp.Compare(a, b));
        Assert.Equal(-cmp.Compare(a, b), cmp.Compare(b, a));
    }

    [Fact]
    public void Measurement_SameDisplayText_KeepsBothIntegerIdsInNumericOrder()
    {
        var two = new TestObservation(TestMeasures.BinaryMeasure.Id, new Parameter(2));
        var ten = two with { Parameter = new Parameter(10) };

        var set = new SortedSet<IObservation>(ObservationComparer.Measurement) { ten, two };

        Assert.Equal<IObservation>([two, ten], set);
    }

    [Fact]
    public void Measurement_TextIds_OrderOrdinally()
    {
        var first = new TestObservation(TestMeasures.BinaryMeasure.Id, new Parameter(0, "Z"));
        var second = first with { Parameter = new Parameter(0, "a") };

        Assert.True(ObservationComparer.Measurement.Compare(first, second) < 0);
        Assert.True(ObservationComparer.Measurement.Compare(second, first) > 0);
    }

    [Fact]
    public void Measurement_UnequalParametersWithoutDistinctOrderedIds_RequireCustomComparer()
    {
        var first = new TestObservation(TestMeasures.BinaryMeasure.Id, new Parameter(1, "same"));
        var second = first with { Parameter = new Parameter(2, "same") };

        _ = Assert.Throws<InvalidOperationException>(() => ObservationComparer.Measurement.Compare(first, second));
        _ = Assert.Throws<InvalidOperationException>(() => ObservationComparer.Measurement.Compare(
            first with { Parameter = new object() }, second with { Parameter = new object() }));
    }

    // An observation orders its own parameter without boxing it. Another IObservation is ordered by the boxed
    // parameter, and a set can hold both, so the two must agree.
    [Fact]
    public void Measurement_OrdersTheSameWithAndWithoutBoxing()
    {
        Parameter[] parameters = [new(2), new(10), new(2, "Z"), new(3, "a"), new(4, "ab")];
        var measure = new Measure<Binary, Parameter>(
            new Uri("https://example.org/ordered"), MeasurementLevel.Nominal, "name", "statement");

        foreach (var left in parameters)
        {
            foreach (var right in parameters)
            {
                IObservation x = Observation.Create(measure, left, true);
                IObservation y = Observation.Create(measure, right, true);
                var boxedX = new TestObservation(measure.Id, left);
                var boxedY = new TestObservation(measure.Id, right);

                var expected = Math.Sign(ObservationComparer.Measurement.Compare(boxedX, boxedY));

                Assert.Equal(left == right, expected == 0);
                Assert.Equal(expected, Math.Sign(ObservationComparer.Measurement.Compare(x, y)));
                Assert.Equal(expected, Math.Sign(ObservationComparer.Measurement.Compare(x, boxedY)));
                Assert.Equal(expected, Math.Sign(ObservationComparer.Measurement.Compare(boxedX, y)));
            }
        }
    }

    [Fact]
    public void Measurement_ParametersWithoutAnIdentifier_OrderByIComparable()
    {
        var measure = new Measure<Binary, int>(
            new Uri("https://example.org/comparable"), MeasurementLevel.Nominal, "name", "statement");
        var first = Observation.Create(measure, -5, true);
        var second = Observation.Create(measure, 3, true);

        Assert.True(ObservationComparer.Measurement.Compare(first, second) < 0);
        Assert.True(ObservationComparer.Measurement.Compare(second, first) > 0);
        Assert.Equal(0, ObservationComparer.Measurement.Compare(first, Observation.Create(measure, -5, false)));
    }

    [Fact]
    public void Measurement_ObservationsWhoseParametersHaveNoOrder_RequireCustomComparer()
    {
        var text = new Measure<Binary, Parameter>(
            new Uri("https://example.org/ambiguous"), MeasurementLevel.Nominal, "name", "statement");
        var plain = new Measure<Binary, Unordered>(
            new Uri("https://example.org/unordered"), MeasurementLevel.Nominal, "name", "statement");

        _ = Assert.Throws<InvalidOperationException>(() => ObservationComparer.Measurement.Compare(
            Observation.Create(text, new Parameter(1, "same"), true),
            Observation.Create(text, new Parameter(2, "same"), true)));
        _ = Assert.Throws<InvalidOperationException>(() => ObservationComparer.Measurement.Compare(
            Observation.Create(plain, new Unordered(1), true),
            Observation.Create(plain, new Unordered(2), true)));
    }

#if !DEBUG
    // Only optimized code avoids the box, so this waits for the just-in-time compiler to optimize the comparison.
    [Fact]
    public void Measurement_DoesNotAllocateForAParameter()
    {
        var measure = new Measure<Binary, Parameter>(
            new Uri("https://example.org/ordered"), MeasurementLevel.Nominal, "name", "statement");
        var one = Observation.Create(measure, new Parameter(1), true);
        var two = Observation.Create(measure, new Parameter(2), true);
        var a = Observation.Create(measure, new Parameter(3, "a"), true);
        var b = Observation.Create(measure, new Parameter(3, "b"), true);
        var deadline = Environment.TickCount64 + 30_000;
        long allocated;

        do
        {
            Thread.Sleep(10);
            allocated = AllocatedByComparisons();
        }
        while (allocated > 0 && Environment.TickCount64 < deadline);

        Assert.Equal(0, allocated);

        long AllocatedByComparisons()
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++)
            {
                _ = ObservationComparer.Measurement.Compare(one, two);
                _ = ObservationComparer.Measurement.Compare(a, b);
            }

            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }
#endif

    private readonly record struct Unordered(int Number);

    private readonly record struct Parameter(ulong Number, string? Text = null) : IObservationParameter
    {
        public MeasurementParameterType ParameterType =>
            Text is null ? MeasurementParameterType.Integer : MeasurementParameterType.Text;

        public ulong GetIntegerId()
        {
            return Number;
        }

        public ReadOnlySpan<char> GetTextId()
        {
            return Text;
        }

        public override string ToString()
        {
            return "same display text";
        }
    }

    [Fact]
    public void Measurement_SameMeasureSameParameter_Equal()
    {
        var cmp = ObservationComparer.Measurement;

        var a = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var b = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), false);

        Assert.Equal(0, cmp.Compare(a, b));
    }

    [Fact]
    public void Measurement_IsStableAcrossInstances()
    {
        var cmp = ObservationComparer.Measurement;

        var a1 = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var a2 = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(1), true);
        var b1 = Observation.Create(TestMeasures.BinaryWithParameter, new TestParameter(2), true);

        Assert.True(cmp.Compare(a1, b1) < 0);
        Assert.True(cmp.Compare(a2, b1) < 0);
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Reflection;
using System.Text.Json.Serialization;

namespace Indelvi.Observations;

public sealed class MeasureTypeCoverageTests
{
    // Unknown is the unset default, not a declared observation shape, so nothing maps it.
    private static readonly MeasureType[] s_declared =
        [.. Enum.GetValues<MeasureType>().Where(static t => t != MeasureType.Unknown)];

    [Theory]
    [InlineData(typeof(Observation<Count>), typeof(IMeasure<Count>))]
    [InlineData(typeof(Observation<Binary, TestParameter>), typeof(IMeasure<Binary, TestParameter>))]
    public void Observation_constructors_require_the_matching_measure(Type observation, Type measure)
    {
        ArgumentNullException.ThrowIfNull(observation);
        var measureParameters = observation.GetConstructors()
            .SelectMany(ctor => ctor.GetParameters())
            .Where(p => typeof(IMeasure).IsAssignableFrom(p.ParameterType));

        Assert.Collection(measureParameters,
            current => Assert.Equal(measure, current.ParameterType),
            historical => Assert.Equal(measure, historical.ParameterType));
    }

    [Theory]
    [InlineData(typeof(Observation))]
    [InlineData(typeof(Measure))]
    public void The_declared_derived_types_are_the_default_registry(Type baseType)
    {
        var declared = GetDerivedTypes(baseType);
        var registered = ObservationShapeRegistry.Default.Shapes.ToDictionary(
            static s => s.MeasureType,
            s => baseType == typeof(Observation) ? s.ObservationDerivedType : s.MeasureDerivedType);

        Assert.Equal(registered.OrderBy(static e => e.Key), declared.OrderBy(static e => e.Key));
    }

    [Fact]
    public void Every_measure_type_declares_a_wire_name()
    {
        foreach (var measureType in s_declared)
        {
            var name = typeof(MeasureType).GetField(measureType.ToString())!
                .GetCustomAttribute<JsonStringEnumMemberNameAttribute>();

            Assert.True(
                name is not null,
                $"{nameof(MeasureType)}.{measureType} has no {nameof(JsonStringEnumMemberNameAttribute)}.");
        }
    }

    [Fact]
    public void RecordingConstraintsMatchTheDeclaredShapes()
    {
        var plain = new HashSet<Type>();
        var qualified = new HashSet<Type>();
        foreach (var type in s_declared)
        {
            Assert.True(MeasureTypeShapes.TryGet(type, out var value, out var hasParameter));
            _ = (hasParameter ? qualified : plain).Add(value);
        }

        foreach (var value in typeof(IObservationValue).Assembly.GetExportedTypes().Where(static type => type.IsValueType))
        {
            Assert.Equal(plain.Contains(value), typeof(IMeasureValue).IsAssignableFrom(value));
            Assert.Equal(qualified.Contains(value), typeof(IParameterizedMeasureValue).IsAssignableFrom(value));
        }
    }

    [Fact]
    public void Every_named_measure_type_carries_a_value_of_its_kind()
    {
        foreach (var measureType in s_declared)
        {
            Assert.True(MeasureTypeShapes.TryGet(measureType, out var valueType, out _), $"{measureType} has no shape.");
            Assert.True(measureType.TryGetValueType(out var kind));
            Assert.Equal(kind, ((IObservationValue)Activator.CreateInstance(valueType)!).ValueType);
        }

        Assert.False(MeasureTypeShapes.TryGet(MeasureType.Unknown, out _, out _));
    }

    [Fact]
    public void The_default_registry_holds_every_named_shape_without_a_parameter()
    {
        var plain = s_declared.Where(static t => MeasureTypeShapes.TryGet(t, out _, out var parameterized) && !parameterized);

        Assert.Equal(plain.Order(), ObservationShapeRegistry.Default.Shapes.Select(static s => s.MeasureType).Order());
    }

    [Fact]
    public void Every_default_shape_is_serializable_by_the_test_context()
    {
        foreach (var shape in ObservationShapeRegistry.Default.Shapes)
        {
            Assert.NotNull(JsonContext.Default.GetTypeInfo(shape.MeasureDerivedType));
            Assert.NotNull(JsonContext.Default.GetTypeInfo(shape.ObservationDerivedType));
        }
    }

    private static Dictionary<MeasureType, Type> GetDerivedTypes(Type baseType)
    {
        return baseType.GetCustomAttributes<JsonDerivedTypeAttribute>(inherit: false)
            .ToDictionary(
                a => (MeasureType)Convert.ToInt32(a.TypeDiscriminator, CultureInfo.InvariantCulture),
                a => a.DerivedType);
    }
}

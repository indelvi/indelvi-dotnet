// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Reflection;
using System.Text.Json;
using Indelvi.Observations;

namespace Indelvi.Language;

/// <summary>
/// Every <see cref="MeasureType"/> has a shape, JSON metadata, a value type and measurement levels. These are
/// declared in several places, so a type missing from one of them fails here.
/// </summary>
public sealed class MeasureTypeCoverageTests
{
    // Unknown is the unset default, not a declared observation shape, so nothing maps it.
    private static readonly MeasureType[] s_declared =
        [.. Enum.GetValues<MeasureType>().Where(static t => t != MeasureType.Unknown)];

    [Fact]
    public void The_language_registry_has_a_shape_for_every_measure_type()
    {
        var registered = LanguageObservationShapes.Registry.Shapes.Select(static s => s.MeasureType).ToArray();

        var missing = s_declared.Except(registered).ToArray();
        var unexpected = registered.Except(s_declared).ToArray();

        Assert.True(
            missing.Length == 0,
            $"No registered shape has the measure type: {string.Join(", ", missing)}.");

        Assert.True(
            unexpected.Length == 0,
            $"A registered shape has an undeclared measure type: {string.Join(", ", unexpected)}.");
    }

    [Fact]
    public void Every_registered_shape_has_matching_measure_and_observation_types()
    {
        foreach (var shape in LanguageObservationShapes.Registry.Shapes)
        {
            Type[] arguments = shape.ParameterType is null
                ? [shape.ValueType]
                : [shape.ValueType, shape.ParameterType];

            Assert.Equal(arguments, shape.MeasureDerivedType.GetGenericArguments());
            Assert.Equal(arguments, shape.ObservationDerivedType.GetGenericArguments());
        }
    }

    [Fact]
    public void Every_declared_type_is_serializable_by_the_test_context()
    {
        foreach (var type in LanguageObservationShapes.Registry.Shapes
            .SelectMany(static s => new[] { s.ObservationDerivedType, s.MeasureDerivedType }))
        {
            Assert.True(
                JsonContext.Default.GetTypeInfo(type) is not null,
                $"{type} is not registered on {nameof(JsonContext)}, so the round-trip tests do not cover it.");
        }
    }

    [Fact]
    public void Every_language_shape_has_source_generated_metadata()
    {
        // A consumer with a source-generated context relies on the language package for these types,
        // so a shape without metadata fails only there, when it is first written.
        var options = new JsonSerializerOptions();

        foreach (var type in LanguageObservationShapes.Shapes
            .SelectMany(static s => new[] { s.ObservationDerivedType, s.MeasureDerivedType }))
        {
            Assert.True(
                LanguageObservationShapes.TypeInfoResolver.GetTypeInfo(type, options) is not null,
                $"{type} has no metadata in the language package's source-generated context.");
        }
    }

    [Fact]
    public void Every_parameter_type_is_resolved_by_the_parameter_provider()
    {
        foreach (var parameterType in LanguageObservationShapes.Registry.Shapes
            .Select(static s => s.ParameterType)
            .OfType<Type>()
            .Distinct())
        {
            var provider = typeof(ObservationParameterProvider<>).MakeGenericType(parameterType);
            var instance = provider.GetField("Default", BindingFlags.Public | BindingFlags.Static)!.GetValue(null);
            var getParameterType = provider.GetMethod(nameof(ObservationParameterProvider<>.GetParameterType))!;

            // Throws for a parameter type that does not implement IObservationParameter, which a
            // registered shape requires.
            var exception = Record.Exception(
                () => getParameterType.Invoke(instance, [Activator.CreateInstance(parameterType)]));

            Assert.True(
                exception is null,
                $"{nameof(ObservationParameterProvider<>)}<{parameterType.Name}> does not resolve a "
                + $"parameter type: {exception?.InnerException?.Message ?? exception?.Message}");
        }
    }

    [Fact]
    public void Every_measure_type_maps_to_the_value_type_its_observation_carries()
    {
        var observations = GetRegisteredTypes(static s => s.ObservationDerivedType);

        foreach (var measureType in s_declared)
        {
            Assert.True(
                measureType.TryGetValueType(out var valueType),
                $"{nameof(MeasureTypeExtensions)}.{nameof(MeasureTypeExtensions.TryGetValueType)} does not map "
                + $"{nameof(MeasureType)}.{measureType}, so no measurement level is valid for it.");

            // The value type is the same for every value of an observation value struct.
            var observationValue = Activator.CreateInstance(observations[measureType].GetGenericArguments()[0]);
            var expected = Assert.IsAssignableFrom<IObservationValue>(observationValue).ValueType;

            Assert.Equal(expected, valueType);
        }

        Assert.False(MeasureType.Unknown.TryGetValueType(out _));
    }

    [Fact]
    public void Every_measure_type_accepts_the_levels_its_value_type_declares()
    {
        var measures = GetRegisteredTypes(static s => s.MeasureDerivedType);

        foreach (var measureType in s_declared)
        {
            // The strongest level is the same for every value of an observation value struct.
            var observationValue = Activator.CreateInstance(measures[measureType].GetGenericArguments()[0]);
            var strongest = Assert.IsAssignableFrom<IObservationValue>(observationValue).StrongestLevel;

            Assert.Contains(strongest, MeasurementLevel.All);

            foreach (var level in MeasurementLevel.All)
            {
                // IsValidFor reads a table by kind of value. The Measure constructor reads the
                // value type. A definition is checked with the first and built with the second,
                // so one that passes the check must not throw when it is built.
                Assert.True(
                    level.IsNoStrongerThan(strongest) == level.IsValidFor(measureType),
                    $"{nameof(MeasurementLevel)}.{nameof(MeasurementLevel.IsValidFor)} and "
                    + $"{nameof(IObservationValue.StrongestLevel)} disagree on whether "
                    + $"{nameof(MeasureType)}.{measureType} can declare '{level}'.");
            }
        }
    }

    private static Dictionary<MeasureType, Type> GetRegisteredTypes(Func<ObservationShape, Type> select)
    {
        return LanguageObservationShapes.Registry.Shapes.ToDictionary(static s => s.MeasureType, select);
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Indelvi.Observations;

public sealed class ObservationShapeRegistryTests
{
    private const string StoredId = "3840829473618409";
    private const long StoredTime = 1733011200000;

    [Fact]
    public void Default_HoldsTheShapesWithoutAParameter()
    {
        Assert.Equal(
            [
                MeasureType.Binary, MeasureType.BehaviorFrequency, MeasureType.Count, MeasureType.Amount,
                MeasureType.SpeechClarity, MeasureType.Completeness,
            ],
            ObservationShapeRegistry.Default.Shapes.Select(static s => s.MeasureType));

        Assert.All(ObservationShapeRegistry.Default.Shapes, static s => Assert.Null(s.ParameterType));
    }

    [Fact]
    public void AValidDefaultDoesNotImplyARecordingShape()
    {
        Assert.True(IsDefaultValid<Proportion>());
        Assert.Equal(Proportion.Zero, default);
        Assert.False(ObservationShapeRegistry.Default.TryGetShape<Proportion>(out _));

        Assert.False(IsDefaultValid<SpeechClarity>());
        Assert.True(ObservationShapeRegistry.Default.TryGetShape<SpeechClarity>(out _));

        static bool IsDefaultValid<T>() where T : struct, IObservationValue
        {
            return T.IsDefaultValid;
        }
    }

    [Fact]
    public void TryGetShapeLooksUpTheExactRegisteredTypes()
    {
        var shape = ObservationShape.Create<Binary, TestParameter>(MeasureType.BinaryWord);
        var registry = ObservationShapeRegistry.Default.WithShapes([shape]);

        Assert.True(registry.TryGetShape<Binary>(out var plain));
        Assert.Equal(MeasureType.Binary, plain.MeasureType);
        Assert.True(registry.TryGetShape<Binary, TestParameter>(out var registered));
        Assert.Same(shape, registered);
        Assert.True(registry.TryGetShape(registered.MeasureType, out var byDiscriminator));
        Assert.Same(registered, byDiscriminator);

        Assert.False(ObservationShapeRegistry.Default.TryGetShape<Binary, TestParameter>(out var absent));
        Assert.Null(absent);
        Assert.False(registry.TryGetShape<Binary, Guid>(out var inMemory));
        Assert.Null(inMemory);
        Assert.False(registry.TryGetShape<YesNo>(out var unsupported));
        Assert.Null(unsupported);
        Assert.False(registry.TryGetShape<Count, TestParameter>(out _));
    }

    [Fact]
    public void ForParameter_WithNullType_Throws()
    {
        _ = Assert.Throws<ArgumentNullException>(() => ObservationShapeRegistry.Default.ForParameter(null!));
    }

    [Fact]
    public void Create_WithUnknown_Throws()
    {
        _ = Assert.Throws<ArgumentException>(() => ObservationShape.Create<Binary>(MeasureType.Unknown));
    }

    [Fact]
    public void Create_WithADeclaredMeasureTypeOfAnotherValue_Throws()
    {
        _ = Assert.Throws<ArgumentException>(() => ObservationShape.Create<Count>(MeasureType.Binary));
        _ = Assert.Throws<ArgumentException>(() => ObservationShape.Create<SpeechClarity, TestParameter>(MeasureType.BinaryWord));

        // Three ratings share a kind of value, but each measure type names one of them.
        _ = Assert.Throws<ArgumentException>(() => ObservationShape.Create<Completeness>(MeasureType.SpeechClarity));
        _ = Assert.Throws<ArgumentException>(() =>
            ObservationShape.Create<BehaviorFrequency, TestParameter>(MeasureType.SpeechClarityWord));
    }

    [Fact]
    public void Create_WithoutTheParameterThatTheMeasureTypeNames_Throws()
    {
        _ = Assert.Throws<ArgumentException>(() => ObservationShape.Create<Binary, TestParameter>(MeasureType.Binary));
        _ = Assert.Throws<ArgumentException>(() => ObservationShape.Create<Binary>(MeasureType.BinaryWord));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(115)]
    [InlineData(9101)]
    public void Create_WithANumberThatHasNoName_Throws(int number)
    {
        _ = Assert.Throws<ArgumentException>("measureType", () => ObservationShape.Create<Binary>((MeasureType)number));
        _ = Assert.Throws<ArgumentException>("measureType", () =>
            ObservationShape.Create<Binary, TestParameter>((MeasureType)number));
    }

    [Fact]
    public void WithShapes_WithAMeasureTypeAlreadyRegistered_Throws()
    {
        var shape = ObservationShape.Create<Binary, TestParameter>(MeasureType.BinaryWord);
        _ = Assert.Throws<ArgumentException>(() => ObservationShapeRegistry.Default.WithShapes([shape, shape]));
    }

    [Fact]
    public void WithShapes_WithAShapeAlreadyRegistered_Throws()
    {
        _ = Assert.Throws<ArgumentException>(
            () => ObservationShapeRegistry.Default.WithShapes(
            [
                ObservationShape.Create<Binary, TestParameter>(TestParameter.BinaryMeasureType),
                ObservationShape.Create<Binary, TestParameter>(MeasureType.BinarySentence),
            ]));
    }

    [Fact]
    public void WithShapes_WithNull_Throws()
    {
        _ = Assert.Throws<ArgumentNullException>(() => ObservationShapeRegistry.Default.WithShapes(null!));
        _ = Assert.Throws<ArgumentException>(() => ObservationShapeRegistry.Default.WithShapes([null!]));
    }

    [Fact]
    public void ModifyJsonTypeInfo_WhenAnotherTypeHasTheDiscriminator_Throws()
    {
        var options = CreateTestOptions(
            typeof(Observation<Completeness, TestParameter>),
            (int)TestParameter.BinaryMeasureType);

        // System.Text.Json also refuses a repeated discriminator, so check that the registry's guard
        // refused it first.
        var exception = Assert.Throws<InvalidOperationException>(
            () => JsonSerializer.Deserialize<Observation>("{}", options));

        Assert.Contains("which the registry gives to", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ModifyJsonTypeInfo_WhenTheShapeHasAnotherDiscriminator_Throws()
    {
        var options = CreateTestOptions(typeof(Observation<Binary, TestParameter>), 9199);

        // System.Text.Json also refuses a repeated derived type, so check that the registry's guard
        // refused it first.
        var exception = Assert.Throws<InvalidOperationException>(
            () => JsonSerializer.Deserialize<Observation>("{}", options));

        Assert.Contains("and the registry gives it", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_registered_parameter_round_trips_its_measure_and_observation(bool sourceGenerated)
    {
        var registry = ObservationShapeRegistry.Default.WithShapes(
            [ObservationShape.Create<Binary, TestParameter>(TestParameter.BinaryMeasureType)]);
        IJsonTypeInfoResolver resolver = sourceGenerated ? JsonContext.Default : new DefaultJsonTypeInfoResolver();
        var options = new JsonSerializerOptions
        {
            TypeInfoResolver = resolver.WithAddedModifier(registry.ModifyJsonTypeInfo),
        };

        var measure = TestMeasures.BinaryWithParameter;
        var definition = JsonSerializer.Serialize<Measure>(measure, options);

        Assert.StartsWith("""{"type":112,""", definition, StringComparison.Ordinal);
        var restored = Assert.IsType<Measure<Binary, TestParameter>>(JsonSerializer.Deserialize<Measure>(definition, options));
        Assert.Equal(measure.Id, restored.Id);
        Assert.Equivalent(measure, restored, strict: true);

        Observation observation = new Observation<Binary, TestParameter>(
            ObservationId.Parse(StoredId, CultureInfo.InvariantCulture),
            DateTimeOffset.FromUnixTimeMilliseconds(StoredTime),
            recorded: null,
            measure.Id,
            new TestParameter(42),
            true);

        var json = JsonSerializer.Serialize(observation, options);

        Assert.StartsWith("""{"d":112,""", json, StringComparison.Ordinal);
        Assert.Equal(observation, JsonSerializer.Deserialize<Observation>(json, options));
        Assert.Equal([TestParameter.BinaryMeasureType], registry.ForParameter<TestParameter>());
    }

    // Declares a derived type of Observation before the registry for the test parameter adds its shapes.
    private static JsonSerializerOptions CreateTestOptions(Type declaredType, int declaredDiscriminator)
    {
        var registry = ObservationShapeRegistry.Default.WithShapes(
            [ObservationShape.Create<Binary, TestParameter>(TestParameter.BinaryMeasureType)]);

        return new JsonSerializerOptions
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver
            {
                Modifiers =
                {
                    typeInfo =>
                    {
                        if (typeInfo.Type == typeof(Observation))
                        {
                            typeInfo.PolymorphismOptions!.DerivedTypes.Add(
                                new JsonDerivedType(declaredType, declaredDiscriminator));
                        }
                    },
                    registry.ModifyJsonTypeInfo,
                },
            },
        };
    }
}

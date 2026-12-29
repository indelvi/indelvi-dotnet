// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Indelvi.Observations;

/// <summary>
/// The observation shapes that an application reads and writes, each identified by its
/// <see cref="MeasureType"/>.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Default"/> holds the shapes without a parameter. <see cref="Measure"/> and
/// <see cref="Observation"/> also declare these as JSON derived types, so they read and write without a
/// registry. A library that defines a parameter type adds its shapes with <see cref="WithShapes"/>.
/// </para>
/// <para>
/// To read and write an added shape as a <see cref="Measure"/> or an <see cref="Observation"/>, use
/// <see cref="CreateJsonOptions"/> or add <see cref="ModifyJsonTypeInfo"/> to a custom resolver. A source-generated
/// resolver must also supply metadata for the added shapes' derived types. Take the type info from the
/// options that use the modified resolver: a source-generated context's own properties resolve through
/// that context alone, without the modifier.
/// </para>
/// <para>
/// A parameter value alone does not identify its shape when two parameter types share a range of
/// integers. Filter stored observations by both the parameter value and the measure types that
/// <see cref="ForParameter{TParam}"/> returns.
/// </para>
/// </remarks>
public sealed class ObservationShapeRegistry
{
    private const string ObservationDiscriminatorPropertyName = "d";
    private const string MeasureDiscriminatorPropertyName = "type";

    private readonly FrozenDictionary<MeasureType, ObservationShape> _byMeasureType;
    // A capability query also accepts types that cannot close a concrete Observation type.
    private readonly FrozenDictionary<(Type Value, Type? Parameter), ObservationShape> _byTypes;
    private readonly FrozenDictionary<Type, IReadOnlyList<MeasureType>> _byParameterType;

    private ObservationShapeRegistry(ObservationShape[] shapes)
    {
        var byMeasureType = new Dictionary<MeasureType, ObservationShape>();
        var byTypes = new Dictionary<(Type Value, Type? Parameter), ObservationShape>();
        var byParameterType = new Dictionary<Type, List<MeasureType>>();

        foreach (var shape in shapes)
        {
            if (shape is null)
            {
                ThrowHelper.ThrowArgumentException("shapes", "A shape is null.");
            }

            if (!byMeasureType.TryAdd(shape.MeasureType, shape))
            {
                ThrowHelper.ThrowArgumentException(
                    "shapes",
                    $"Two shapes have the measure type {shape.MeasureType}: {byMeasureType[shape.MeasureType]} and {shape}.");
            }

            var types = (shape.ValueType, shape.ParameterType);
            if (!byTypes.TryAdd(types, shape))
            {
                ThrowHelper.ThrowArgumentException(
                    "shapes",
                    $"Two measure types have the shape {shape.ObservationDerivedType}: "
                    + $"{byTypes[types].MeasureType} and {shape.MeasureType}.");
            }

            if (shape.ParameterType is not null)
            {
                if (!byParameterType.TryGetValue(shape.ParameterType, out var measureTypes))
                {
                    measureTypes = [];
                    byParameterType[shape.ParameterType] = measureTypes;
                }

                measureTypes.Add(shape.MeasureType);
            }
        }

        Shapes = shapes.AsReadOnly();
        _byMeasureType = byMeasureType.ToFrozenDictionary();
        _byTypes = byTypes.ToFrozenDictionary();
        _byParameterType = byParameterType.ToFrozenDictionary(
            static entry => entry.Key,
            static IReadOnlyList<MeasureType> (entry) => entry.Value.ToArray().AsReadOnly());
    }

    /// <summary>
    /// Gets a registry of the shapes without a parameter, which <see cref="Measure"/> and
    /// <see cref="Observation"/> declare as JSON derived types.
    /// </summary>
    public static ObservationShapeRegistry Default { get; } = new(
    [
        ObservationShape.Create<Binary>(MeasureType.Binary),
        ObservationShape.Create<BehaviorFrequency>(MeasureType.BehaviorFrequency),
        ObservationShape.Create<Count>(MeasureType.Count),
        ObservationShape.Create<Amount>(MeasureType.Amount),
        ObservationShape.Create<SpeechClarity>(MeasureType.SpeechClarity),
        ObservationShape.Create<Completeness>(MeasureType.Completeness),
    ]);

    /// <summary>
    /// Gets the registered shapes, in the order they were added.
    /// </summary>
    public IReadOnlyList<ObservationShape> Shapes { get; }

    /// <summary>
    /// Returns a registry of these shapes and <paramref name="shapes"/>.
    /// </summary>
    /// <param name="shapes">The shapes to add.</param>
    /// <exception cref="ArgumentNullException"><paramref name="shapes"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A shape is <see langword="null"/>, two shapes have the same
    /// measure type, or two measure types have the same shape.</exception>
    public ObservationShapeRegistry WithShapes(IEnumerable<ObservationShape> shapes)
    {
        ArgumentNullException.ThrowIfNull(shapes);

        return new ObservationShapeRegistry([.. Shapes, .. shapes]);
    }

    /// <summary>
    /// Gets the shape whose measure type is <paramref name="measureType"/>.
    /// </summary>
    /// <param name="measureType">The measure type.</param>
    /// <param name="shape">When this method returns <see langword="true"/>, the shape; otherwise,
    /// <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if a shape has the measure type; otherwise, <see langword="false"/>.</returns>
    public bool TryGetShape(MeasureType measureType, [NotNullWhen(true)] out ObservationShape? shape)
    {
        return _byMeasureType.TryGetValue(measureType, out shape);
    }

    /// <summary>Looks up the registered shape for observations without a parameter.</summary>
    /// <typeparam name="TValue">The value to record.</typeparam>
    /// <param name="shape">The matching shape, or <see langword="null"/> if none is registered.</param>
    /// <returns>Whether this registry has a discriminator for <see cref="Observation{TValue}"/>.</returns>
    public bool TryGetShape<TValue>([NotNullWhen(true)] out ObservationShape? shape)
        where TValue : struct, IEquatable<TValue>, IObservationValue
    {
        return _byTypes.TryGetValue((typeof(TValue), null), out shape);
    }

    /// <summary>Looks up the registered shape for an exact value and parameter type pair.</summary>
    /// <typeparam name="TValue">The value to record.</typeparam>
    /// <typeparam name="TParam">The parameter that qualifies the measure.</typeparam>
    /// <param name="shape">The matching shape, or <see langword="null"/> if none is registered.</param>
    /// <returns>Whether this registry has a discriminator for <see cref="Observation{TValue, TParam}"/>.</returns>
    /// <remarks>Parameters used only in memory need not implement <see cref="IObservationParameter"/>.
    /// For those parameters this method returns <see langword="false"/>.</remarks>
    public bool TryGetShape<TValue, TParam>([NotNullWhen(true)] out ObservationShape? shape)
        where TValue : struct, IEquatable<TValue>, IObservationValue
        where TParam : struct, IEquatable<TParam>
    {
        return _byTypes.TryGetValue((typeof(TValue), typeof(TParam)), out shape);
    }

    /// <summary>
    /// Returns the measure types whose observations carry a <typeparamref name="TParam"/> parameter, or an
    /// empty list when no registered shape takes one.
    /// </summary>
    /// <typeparam name="TParam">The observation parameter type.</typeparam>
    public IReadOnlyList<MeasureType> ForParameter<TParam>()
        where TParam : struct, IEquatable<TParam>
    {
        return ForParameter(typeof(TParam));
    }

    /// <summary>
    /// Returns the measure types whose observations carry a <paramref name="parameterType"/> parameter, or an
    /// empty list when no registered shape takes one.
    /// </summary>
    /// <param name="parameterType">The observation parameter type.</param>
    /// <exception cref="ArgumentNullException"><paramref name="parameterType"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<MeasureType> ForParameter(Type parameterType)
    {
        ArgumentNullException.ThrowIfNull(parameterType);

        return _byParameterType.TryGetValue(parameterType, out var measureTypes)
            ? measureTypes
            : [];
    }

    /// <summary>
    /// Creates reusable options for reading and writing compact measures and observations.
    /// Rejects duplicate properties and permits the omission of optional fields in older records.
    /// </summary>
    /// <param name="resolver">A generated context or resolver with metadata for the registered types.</param>
    public JsonSerializerOptions CreateJsonOptions(IJsonTypeInfoResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        return new JsonSerializerOptions
        {
            TypeInfoResolver = resolver.WithAddedModifier(ModifyJsonTypeInfo),
            AllowDuplicateProperties = false,
            // The compact format omits default recording times and measure sequence numbers.
            RespectRequiredConstructorParameters = false,
        };
    }

    /// <summary>
    /// Adds the registered shapes to the JSON derived types of <see cref="Measure"/> and
    /// <see cref="Observation"/>. Use it as a type-info resolver modifier.
    /// </summary>
    /// <remarks>
    /// Reading a document that does not start with its discriminator then throws <see cref="JsonException"/>, as
    /// other invalid documents do. Without the modifier, it throws <see cref="NotSupportedException"/>.
    /// </remarks>
    /// <param name="typeInfo">The type info to modify. Types other than <see cref="Measure"/> and
    /// <see cref="Observation"/> are left unchanged.</param>
    /// <exception cref="ArgumentNullException"><paramref name="typeInfo"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The type info already declares a registered shape's
    /// derived type or discriminator with another discriminator or derived type.</exception>
    public void ModifyJsonTypeInfo(JsonTypeInfo typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);

        if (typeInfo.Type == typeof(Observation))
        {
            AddDerivedTypes(typeInfo, ObservationDiscriminatorPropertyName, static shape => shape.ObservationDerivedType);
        }
        else if (typeInfo.Type == typeof(Measure))
        {
            AddDerivedTypes(typeInfo, MeasureDiscriminatorPropertyName, static shape => shape.MeasureDerivedType);
        }
    }

    private void AddDerivedTypes(
        JsonTypeInfo typeInfo,
        string discriminatorPropertyName,
        Func<ObservationShape, Type> getDerivedType)
    {
        // The serializer creates the abstract type only when it finds no discriminator before the other properties.
        typeInfo.CreateObject = () => throw new JsonException(
            $"{typeInfo.Type.Name} JSON must start with its discriminator ('{discriminatorPropertyName}').");

        var polymorphism = typeInfo.PolymorphismOptions ??= new JsonPolymorphismOptions
        {
            TypeDiscriminatorPropertyName = discriminatorPropertyName,
        };

        var declared = polymorphism.DerivedTypes.ToDictionary(
            static derived => derived.DerivedType,
            static derived => derived.TypeDiscriminator);

        foreach (var shape in Shapes)
        {
            var derivedType = getDerivedType(shape);
            var discriminator = (int)shape.MeasureType;

            if (declared.TryGetValue(derivedType, out var existing))
            {
                if (existing is not int existingDiscriminator || existingDiscriminator != discriminator)
                {
                    ThrowHelper.ThrowInvalidOperationException(
                        $"{typeInfo.Type.Name} declares {derivedType} with the discriminator {existing}, "
                        + $"and the registry gives it {discriminator}.");
                }

                continue;
            }

            if (declared.Values.Any(value => value is int other && other == discriminator))
            {
                ThrowHelper.ThrowInvalidOperationException(
                    $"{typeInfo.Type.Name} declares another type with the discriminator {discriminator}, "
                    + $"which the registry gives to {derivedType}.");
            }

            polymorphism.DerivedTypes.Add(new JsonDerivedType(derivedType, discriminator));
            declared.Add(derivedType, discriminator);
        }
    }
}

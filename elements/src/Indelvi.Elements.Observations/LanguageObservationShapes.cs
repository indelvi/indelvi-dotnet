// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Observations;
using Indelvi.Speech;

namespace Indelvi.Elements;

/// <summary>
/// The observation shapes whose parameter is a <see cref="SpeechSound"/>, <see cref="WordId"/>,
/// <see cref="SentenceId"/> or <see cref="ChecklistItemId"/>.
/// </summary>
/// <remarks>
/// <para>
/// Stored measures and observations hold the number of the shape's <see cref="MeasureType"/>.
/// </para>
/// <para>
/// To read and write these shapes as a <see cref="Measure"/> or an <see cref="Observation"/>, pass a resolver
/// for those base types to <see cref="CreateJsonOptions"/>. To change existing options, assign the resolver that
/// <see cref="AddTo"/> returns to <see cref="JsonSerializerOptions.TypeInfoResolver"/>.
/// </para>
/// <para>
/// Take the type info from the options, for example with <c>options.GetTypeInfo(typeof(Observation))</c>. A
/// source-generated context's own properties, such as <c>MyContext.Default.Observation</c>, resolve through that
/// context alone and leave these shapes out.
/// </para>
/// <para>
/// To filter stored observations by a parameter, pair the parameter value with the measure types that
/// <see cref="ObservationShapeRegistry.ForParameter{TParam}"/> returns from <see cref="Registry"/>: a word,
/// a sentence and a checklist item can share a number.
/// </para>
/// </remarks>
public static class LanguageObservationShapes
{
    /// <summary>
    /// Gets the 16 shapes, one for each kind of value and parameter.
    /// </summary>
    public static IReadOnlyList<ObservationShape> Shapes { get; } =
    [
        ObservationShape.Create<Binary, SpeechSound>(MeasureType.BinarySpeechSound),
        ObservationShape.Create<Binary, WordId>(MeasureType.BinaryWord),
        ObservationShape.Create<Binary, SentenceId>(MeasureType.BinarySentence),
        ObservationShape.Create<Binary, ChecklistItemId>(MeasureType.BinaryChecklistItem),
        ObservationShape.Create<BehaviorFrequency, SpeechSound>(MeasureType.BehaviorFrequencySpeechSound),
        ObservationShape.Create<BehaviorFrequency, WordId>(MeasureType.BehaviorFrequencyWord),
        ObservationShape.Create<BehaviorFrequency, SentenceId>(MeasureType.BehaviorFrequencySentence),
        ObservationShape.Create<BehaviorFrequency, ChecklistItemId>(MeasureType.BehaviorFrequencyChecklistItem),
        ObservationShape.Create<SpeechClarity, SpeechSound>(MeasureType.SpeechClaritySpeechSound),
        ObservationShape.Create<SpeechClarity, WordId>(MeasureType.SpeechClarityWord),
        ObservationShape.Create<SpeechClarity, SentenceId>(MeasureType.SpeechClaritySentence),
        ObservationShape.Create<SpeechClarity, ChecklistItemId>(MeasureType.SpeechClarityChecklistItem),
        ObservationShape.Create<Completeness, SpeechSound>(MeasureType.CompletenessSpeechSound),
        ObservationShape.Create<Completeness, WordId>(MeasureType.CompletenessWord),
        ObservationShape.Create<Completeness, SentenceId>(MeasureType.CompletenessSentence),
        ObservationShape.Create<Completeness, ChecklistItemId>(MeasureType.CompletenessChecklistItem),
    ];

    /// <summary>
    /// Gets a registry of the shapes without a parameter and of <see cref="Shapes"/>.
    /// </summary>
    public static ObservationShapeRegistry Registry { get; } = ObservationShapeRegistry.Default.WithShapes(Shapes);

    /// <summary>
    /// Gets source-generated JSON metadata for the measure and observation types of <see cref="Shapes"/>.
    /// </summary>
    public static IJsonTypeInfoResolver TypeInfoResolver => LanguageObservationJsonContext.Default;

    /// <summary>
    /// Creates reusable options for compact measures and observations, including the language shapes.
    /// </summary>
    /// <param name="resolver">A resolver or generated context for <see cref="Measure"/> and
    /// <see cref="Observation"/>. Its metadata takes precedence over <see cref="TypeInfoResolver"/>.</param>
    /// <returns>Options that reject duplicate properties and allow older records to omit optional fields.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resolver"/> is <see langword="null"/>.</exception>
    public static JsonSerializerOptions CreateJsonOptions(IJsonTypeInfoResolver resolver)
    {
        return Registry.CreateJsonOptions(CombineResolvers(resolver));
    }

    /// <summary>
    /// Returns a resolver that adds <see cref="Shapes"/> to the JSON derived types of <see cref="Measure"/>
    /// and <see cref="Observation"/>.
    /// </summary>
    /// <remarks>
    /// The original resolver remains unchanged. If JSON has the same property twice, default options use the last
    /// one. To refuse such JSON, as <see cref="CreateJsonOptions"/> does, set
    /// <see cref="JsonSerializerOptions.AllowDuplicateProperties"/> to <see langword="false"/>. Leave
    /// <see cref="JsonSerializerOptions.RespectRequiredConstructorParameters"/> as
    /// <see langword="false"/>, because the compact form leaves out optional values.
    /// </remarks>
    /// <param name="resolver">The resolver to extend. Its metadata takes precedence, and
    /// <see cref="TypeInfoResolver"/> supplies the shapes' types when it has none.</param>
    /// <exception cref="ArgumentNullException"><paramref name="resolver"/> is <see langword="null"/>.</exception>
    public static IJsonTypeInfoResolver AddTo(IJsonTypeInfoResolver resolver)
    {
        return CombineResolvers(resolver).WithAddedModifier(Registry.ModifyJsonTypeInfo);
    }

    private static IJsonTypeInfoResolver CombineResolvers(IJsonTypeInfoResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        return JsonTypeInfoResolver.Combine(resolver, TypeInfoResolver);
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;

namespace Indelvi.Observations;

/// <summary>
/// The value type of each named <see cref="MeasureType"/>, and whether a parameter qualifies it. The named
/// values are the full set, so a measure or observation whose shape none of them describes cannot be stored.
/// </summary>
internal static class MeasureTypeShapes
{
    /// <summary>Gets the value type of a named measure type, and whether it takes a parameter.</summary>
    /// <returns><see langword="false"/> for <see cref="MeasureType.Unknown"/> and any number without a name.</returns>
    internal static bool TryGet(MeasureType measureType, [NotNullWhen(true)] out Type? valueType, out bool hasParameter)
    {
        (valueType, hasParameter) = measureType switch
        {
            MeasureType.Binary => (typeof(Binary), false),
            MeasureType.BinarySpeechSound or MeasureType.BinaryWord or MeasureType.BinarySentence
                or MeasureType.BinaryChecklistItem => (typeof(Binary), true),
            MeasureType.BehaviorFrequency => (typeof(BehaviorFrequency), false),
            MeasureType.BehaviorFrequencySpeechSound or MeasureType.BehaviorFrequencyWord
                or MeasureType.BehaviorFrequencySentence or MeasureType.BehaviorFrequencyChecklistItem
                => (typeof(BehaviorFrequency), true),
            MeasureType.Count => (typeof(Count), false),
            MeasureType.Amount => (typeof(Amount), false),
            MeasureType.SpeechClarity => (typeof(SpeechClarity), false),
            MeasureType.SpeechClaritySpeechSound or MeasureType.SpeechClarityWord or MeasureType.SpeechClaritySentence
                or MeasureType.SpeechClarityChecklistItem => (typeof(SpeechClarity), true),
            MeasureType.Completeness => (typeof(Completeness), false),
            MeasureType.CompletenessSpeechSound or MeasureType.CompletenessWord or MeasureType.CompletenessSentence
                or MeasureType.CompletenessChecklistItem => (typeof(Completeness), true),
            MeasureType.Unknown => (null, false),
            _ => (null, false),
        };

        return valueType is not null;
    }

    /// <summary>
    /// Throws <see cref="NotSupportedException"/> unless a named measure type carries <typeparamref name="TValue"/>,
    /// with a parameter or without one.
    /// </summary>
    internal static void EnsureSupported<TValue>(bool hasParameter)
        where TValue : struct, IObservationValue
    {
        if (!(hasParameter ? Support<TValue>.WithParameter : Support<TValue>.Plain))
        {
            var supported = string.Join(", ", SupportedValueTypes(hasParameter).Distinct().Select(static t => t.Name));
            throw new NotSupportedException(
                $"No measure type carries {typeof(TValue).Name} values{(hasParameter ? " with a parameter" : "")}, "
                + $"so they cannot be stored. Use one of {supported}.");
        }
    }

    private static IEnumerable<Type> SupportedValueTypes(bool hasParameter)
    {
        foreach (var measureType in Enum.GetValues<MeasureType>())
        {
            if (TryGet(measureType, out var valueType, out var parameterized) && parameterized == hasParameter)
            {
                yield return valueType;
            }
        }
    }

    // Computed once for each closed value type, because a constructor checks it every time.
    private static class Support<TValue>
    {
        public static readonly bool Plain = SupportedValueTypes(hasParameter: false).Contains(typeof(TValue));
        public static readonly bool WithParameter = SupportedValueTypes(hasParameter: true).Contains(typeof(TValue));
    }
}

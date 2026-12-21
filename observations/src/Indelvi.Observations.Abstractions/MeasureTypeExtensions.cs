// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Extension methods for <see cref="MeasureType"/>.
/// </summary>
public static class MeasureTypeExtensions
{
    /// <summary>
    /// Gets the type of value that observations of the specified measure type carry.
    /// </summary>
    /// <param name="measureType">The measure type.</param>
    /// <param name="valueType">When this method returns <see langword="true"/>, the type of value
    /// observed; otherwise, the default value.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="measureType"/> is a declared observation shape;
    /// <see langword="false"/> if it is <see cref="MeasureType.Unknown"/> or is not defined.
    /// </returns>
    public static bool TryGetValueType(this MeasureType measureType, out MeasurementValueType valueType)
    {
        switch (measureType)
        {
            case MeasureType.Binary:
            case MeasureType.BinarySpeechSound:
            case MeasureType.BinaryWord:
            case MeasureType.BinarySentence:
            case MeasureType.BinaryChecklistItem:
                valueType = MeasurementValueType.Binary;
                return true;
            case MeasureType.BehaviorFrequency:
            case MeasureType.BehaviorFrequencySpeechSound:
            case MeasureType.BehaviorFrequencyWord:
            case MeasureType.BehaviorFrequencySentence:
            case MeasureType.BehaviorFrequencyChecklistItem:
            case MeasureType.SpeechClarity:
            case MeasureType.SpeechClaritySpeechSound:
            case MeasureType.SpeechClarityWord:
            case MeasureType.SpeechClaritySentence:
            case MeasureType.SpeechClarityChecklistItem:
            case MeasureType.Completeness:
            case MeasureType.CompletenessSpeechSound:
            case MeasureType.CompletenessWord:
            case MeasureType.CompletenessSentence:
            case MeasureType.CompletenessChecklistItem:
                valueType = MeasurementValueType.Category;
                return true;
            case MeasureType.Count:
                valueType = MeasurementValueType.Count;
                return true;
            case MeasureType.Amount:
                valueType = MeasurementValueType.Amount;
                return true;
            case MeasureType.Unknown:
            default:
                valueType = default;
                return false;
        }
    }
}

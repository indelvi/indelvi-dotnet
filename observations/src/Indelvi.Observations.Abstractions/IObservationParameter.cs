// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;

namespace Indelvi.Observations;

/// <summary>
/// A parameter that identifies the item an observation is about, such as a word, in addition to its measure.
/// </summary>
/// <remarks>
/// If the default value of the type is not a valid identifier, throw <see cref="ParameterTypeMismatchException"/>
/// from the identifier method for that value. An observation then refuses it as its parameter.
/// </remarks>
public interface IObservationParameter
{
    /// <summary>
    /// The minimum value of an integer parameter identifier.
    /// </summary>
    const ulong MinIntegerId = 0u;

    /// <summary>
    /// The maximum integer identifier, limited to the JSON safe integer range.
    /// </summary>
    const ulong MaxIntegerId = ObservationsNumberHelper.MaxJsonSafeInteger;

    /// <summary>
    /// Gets the minimum length of a text parameter identifier in UTF-16 code units.
    /// </summary>
    static int MinTextLength => 1;

    /// <summary>
    /// Gets the maximum length of a text parameter identifier in UTF-16 code units.
    /// </summary>
    static int MaxTextLength => 16;

    /// <summary>
    /// Gets the type of identifier provided by the parameter.
    /// </summary>
    /// <remarks>An uninitialized parameter can report its identifier type even when it has no identifier.</remarks>
    MeasurementParameterType ParameterType { get; }

    /// <summary>
    /// Gets an integer to identify the parameter. The value must be greater than or equal to
    /// <see cref="MinIntegerId"/> and less than or equal to
    /// <see cref="MaxIntegerId"/>.
    /// </summary>
    /// <exception cref="ParameterTypeMismatchException">The parameter uses a text identifier or
    /// has no integer identifier in its current state.</exception>
    ulong GetIntegerId();

    /// <summary>
    /// Gets a text identifier with a length from <see cref="MinTextLength"/> through
    /// <see cref="MaxTextLength"/> UTF-16 code units.
    /// </summary>
    /// <exception cref="ParameterTypeMismatchException">The parameter uses an integer identifier or
    /// has no text identifier in its current state.</exception>
    ReadOnlySpan<char> GetTextId();

    /// <summary>
    /// Throws a <see cref="ParameterTypeMismatchException"/> indicating that the observation
    /// parameter does not support the requested parameter type.
    /// </summary>
    /// <typeparam name="T">The return type expected by the caller (never returned).</typeparam>
    [DoesNotReturn]
    static T ThrowParameterMismatchException<T>()
    {
        throw new ParameterTypeMismatchException(
            "The observation parameter does not support the requested parameter type.");
    }
}

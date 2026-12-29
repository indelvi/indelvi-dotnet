// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>Reads the identifier of a parameter that implements <see cref="IObservationParameter"/>.</summary>
public static class ObservationParameterExtensions
{
    /// <summary>Gets the kind of identifier used by this parameter.</summary>
    /// <remarks>An uninitialized parameter can report its identifier type even when it has no identifier.</remarks>
    public static MeasurementParameterType GetParameterType<TParam>(this TParam parameter)
        where TParam : struct, IObservationParameter
    {
        return parameter.ParameterType;
    }

    /// <summary>Gets the integer identifier of this parameter.</summary>
    /// <exception cref="ParameterTypeMismatchException">The parameter uses a text identifier or
    /// has no integer identifier in its current state.</exception>
    public static ulong GetIntegerId<TParam>(this TParam parameter)
        where TParam : struct, IObservationParameter
    {
        return parameter.GetIntegerId();
    }

    /// <summary>Gets the text identifier of this parameter.</summary>
    /// <exception cref="ParameterTypeMismatchException">The parameter uses an integer identifier or
    /// has no text identifier in its current state.</exception>
    public static ReadOnlySpan<char> GetTextId<TParam>(this TParam parameter)
        where TParam : struct, IObservationParameter
    {
        return parameter.GetTextId();
    }
}

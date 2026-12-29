// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>Reads the identifier of a parameter that implements <see cref="IObservationParameter"/>.</summary>
public static class ObservationParameterExtensions
{
    /// <summary>Gets the kind of identifier used by this parameter.</summary>
    public static MeasurementParameterType GetParameterType<TParam>(this TParam parameter)
        where TParam : struct, IObservationParameter
    {
        return parameter.ParameterType;
    }

    /// <summary>Gets the integer identifier of this parameter.</summary>
    /// <exception cref="ParameterTypeMismatchException">The parameter uses a text identifier.</exception>
    public static ulong GetIntegerId<TParam>(this TParam parameter)
        where TParam : struct, IObservationParameter
    {
        return parameter.GetIntegerId();
    }

    /// <summary>Gets the text identifier of this parameter.</summary>
    /// <exception cref="ParameterTypeMismatchException">The parameter uses an integer identifier.</exception>
    public static ReadOnlySpan<char> GetTextId<TParam>(this TParam parameter)
        where TParam : struct, IObservationParameter
    {
        return parameter.GetTextId();
    }
}

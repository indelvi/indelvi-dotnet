// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Axiotypic.Values.Primitives.Hashing;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

/// <summary>
/// Defines a location on the surface of the Earth as defined by a <see cref="Latitude"/>
/// and <see cref="Longitude"/> that are accurate to within a specified <see cref="Accuracy"/>.
/// Longitude and latitude are defined in terms of the World Geodetic System 2D coordinate
/// system - WGS 84 (G2139) / EPSG:4326.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct GroundPoint : IRepeatableHash64
{
    /// <summary>
    /// Initializes a new <see cref="GroundPoint"/> with the specified coordinates and accuracy.
    /// </summary>
    /// <param name="latitude">The latitude in degrees, in the inclusive range -90 to 90.</param>
    /// <param name="longitude">The longitude in degrees, in the inclusive range -180 to 180.</param>
    /// <param name="accuracy">The accuracy of the location.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="latitude"/> or
    /// <paramref name="longitude"/> is not finite or is outside the permitted range.</exception>
    public GroundPoint(double latitude, double longitude, Length accuracy)
    {
        if (!IsValidLatitude(latitude))
        {
            throw new ArgumentOutOfRangeException(nameof(latitude), latitude,
                "Latitude must be a finite value in the inclusive range -90 to 90.");
        }

        if (!IsValidLongitude(longitude))
        {
            throw new ArgumentOutOfRangeException(nameof(longitude), longitude,
                "Longitude must be a finite value in the inclusive range -180 to 180.");
        }

        Latitude = latitude;
        Longitude = longitude;
        Accuracy = accuracy;
    }

    /// <summary>
    /// Initializes a new <see cref="GroundPoint"/> when deserializing.
    /// </summary>
    /// <remarks>
    /// System.Text.Json binds the parameters by name. The accuracy comes first only to give this constructor a
    /// different signature. A missing coordinate takes its default, which is not a number, so that it cannot read
    /// as zero.
    /// </remarks>
    /// <exception cref="JsonException">A coordinate is missing or outside the permitted range.</exception>
    [JsonConstructor]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [OverloadResolutionPriority(-1)]
    public GroundPoint(Length accuracy, double latitude = double.NaN, double longitude = double.NaN)
    {
        if (!IsValidLatitude(latitude))
        {
            throw new JsonException("A ground point requires a 'latitude' from -90 to 90.");
        }

        if (!IsValidLongitude(longitude))
        {
            throw new JsonException("A ground point requires a 'longitude' from -180 to 180.");
        }

        Latitude = latitude;
        Longitude = longitude;
        Accuracy = accuracy;
    }

    /// <summary>
    /// Gets the latitude in degrees.
    /// </summary>
    [JsonPropertyName("latitude")]
    public double Latitude { get; }

    /// <summary>
    /// Gets the longitude in degrees.
    /// </summary>
    [JsonPropertyName("longitude")]
    public double Longitude { get; }

    /// <summary>
    /// Gets the accuracy of the location.
    /// </summary>
    [JsonPropertyName("accuracy")]
    public Length Accuracy { get; }

    // Comparisons with a value that is not a number are false.
    private static bool IsValidLatitude(double value)
    {
        return value is >= -90 and <= 90;
    }

    private static bool IsValidLongitude(double value)
    {
        return value is >= -180 and <= 180;
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        // Positive and negative zero compare equal, including in the length's underlying double.
        var h0 = RepeatableHash64Provider.Default.GetRepeatableHashCode(Latitude == 0 ? 0d : Latitude);
        var h1 = RepeatableHash64Provider.Default.GetRepeatableHashCode(Longitude == 0 ? 0d : Longitude);
        var h2 = (Accuracy == Length.Zero ? Length.Zero : Accuracy).GetRepeatableHashCode();
        return RepeatableHash64Provider.Default.CombineHashCodes(h0, h1, h2);
    }
}

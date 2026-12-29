// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Observations;

/// <summary>
/// A value that expresses a ratio as a signed percentage in the inclusive range -100 to 100.
/// </summary>
[DivisibleValue(ImplicitDowncast = false)]
[JsonConverter(typeof(JsonDecimalValueConverter<Percent>))]
[StructLayout(LayoutKind.Sequential)]
public readonly partial struct Percent : IDivisibleValue<Percent, decimal>, IUtf8SpanSerializable<Percent>
{
    /// <summary>
    /// Gets the maximum length, in characters, of the serialized representation of a <see cref="Percent"/>.
    /// </summary>
    public static int MaxSerializedCharLength => 32;

    /// <summary>
    /// Gets the maximum length, in bytes, of the serialized representation of a <see cref="Percent"/>.
    /// </summary>
    public static int MaxSerializedByteLength => 32;

    /// <summary>
    /// Gets a <see cref="Percent"/> representing zero.
    /// </summary>
    public static Percent Zero { get; } = new(0);

    /// <summary>
    /// Initializes a new <see cref="Percent"/> from the specified value.
    /// </summary>
    /// <param name="value">The underlying value, in the inclusive range -100 to 100.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is less than -100 or
    /// greater than 100.</exception>
    public Percent(decimal value) : this(value, false) { }

    /// <summary>
    /// Determines whether the specified value is a valid <see cref="Percent"/> value.
    /// </summary>
    public static bool IsValidValue(decimal value)
    {
        return value is >= -100m and <= 100m;
    }

    /// <summary>
    /// Returns this percentage expressed as a <see cref="SignedRatio"/>.
    /// </summary>
    public SignedRatio ToSignedRatio()
    {
        return (SignedRatio)(_value / 100m);
    }

    /// <summary>
    /// Converts a <see cref="SignedRatio"/> to a <see cref="Percent"/>.
    /// </summary>
    public static explicit operator Percent(SignedRatio value)
    {
        return FromSignedRatio(value);
    }

    /// <summary>
    /// Returns the specified <see cref="SignedRatio"/> expressed as a <see cref="Percent"/>.
    /// </summary>
    public static Percent FromSignedRatio(SignedRatio value)
    {
        return new((decimal)value * 100m);
    }
}

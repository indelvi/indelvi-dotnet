// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;

namespace Indelvi.Observations;

/// <summary>Creates reversible, scheme-qualified target keys for assessment protocols.</summary>
public static class TargetCodec
{
    /// <summary>Uses invariant, unsigned decimal digits with no padding after the scheme.</summary>
    /// <exception cref="ArgumentException">The scheme is blank or contains a colon.</exception>
    public static TargetCodec<TParam> Integer<TParam>(string scheme, Func<ulong, TParam> decode)
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        ArgumentNullException.ThrowIfNull(decode);
        return new TargetCodec<TParam>(scheme, decode, null);
    }

    /// <summary>Preserves the complete ordinal text suffix, including embedded colons.</summary>
    /// <exception cref="ArgumentException">The scheme is blank or contains a colon.</exception>
    public static TargetCodec<TParam> Text<TParam>(string scheme, Func<string, TParam> decode)
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        ArgumentNullException.ThrowIfNull(decode);
        return new TargetCodec<TParam>(scheme, null, decode);
    }
}

/// <summary>Checks both target identity and canonical spelling on each conversion.</summary>
/// <remarks>Use a deterministic decoder. Reject invalid identifiers with an argument or format exception.</remarks>
public sealed class TargetCodec<TParam> where TParam : struct, IEquatable<TParam>, IObservationParameter
{
    private readonly Func<ulong, TParam>? _integer;
    private readonly Func<string, TParam>? _text;
    private readonly string _prefix;

    internal TargetCodec(string scheme, Func<ulong, TParam>? integer, Func<string, TParam>? text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scheme);
        if (scheme.Contains(':', StringComparison.Ordinal))
        {
            throw new ArgumentException("A target scheme cannot contain a colon.", nameof(scheme));
        }

        Scheme = scheme;
        _prefix = scheme + ":";
        _integer = integer;
        _text = text;
    }

    /// <summary>The vocabulary and revision that qualify these identifiers.</summary>
    public string Scheme { get; }

    internal MeasurementParameterType Kind =>
        _integer is null ? MeasurementParameterType.Text : MeasurementParameterType.Integer;

    internal object Identity => (Scheme, _integer, _text);

    /// <summary>Encodes a target and verifies that the decoder reconstructs it.</summary>
    /// <remarks>An exception from the decoder is not caught.</remarks>
    /// <exception cref="ArgumentException">The target has another type of identifier, does not round-trip, or has text
    /// that JSON cannot hold.</exception>
    /// <exception cref="ParameterTypeMismatchException">The target has no identifier.</exception>
    public string Encode(TParam parameter)
    {
        var key = _integer is not null
            ? _prefix + IntegerId(parameter, nameof(parameter)).ToString(CultureInfo.InvariantCulture)
            : string.Concat(_prefix, TextId(parameter, nameof(parameter)));
        if (!Decode(key, nameof(parameter)).Equals(parameter))
        {
            throw new ArgumentException("The target does not round-trip.", nameof(parameter));
        }

        return key;
    }

    /// <summary>Checks the spelling before calling the decoder, then verifies the returned identifier.</summary>
    /// <remarks>An exception from the decoder is not caught.</remarks>
    /// <exception cref="ArgumentException">The key has another scheme or is not canonical.</exception>
    public TParam Decode(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return Decode(key, nameof(key));
    }

    /// <summary>Attempts to encode a target and verify that decoding the key restores it.</summary>
    /// <param name="parameter">The target to encode.</param>
    /// <param name="key">The canonical key on success, or <see langword="null"/> on failure.</param>
    /// <returns>Whether the target has a valid, reversible identifier for this scheme.</returns>
    /// <remarks>Argument, format, overflow and parameter type mismatch exceptions indicate rejected input.
    /// Other exceptions from the parameter or decoder propagate to the caller.</remarks>
    public bool TryEncode(TParam parameter, [NotNullWhen(true)] out string? key)
    {
        try
        {
            key = Encode(parameter);
            return true;
        }
        catch (Exception exception) when (IsRejection(exception))
        {
            key = null;
            return false;
        }
    }

    /// <summary>Attempts to decode a canonical key and verify the target's identifier.</summary>
    /// <param name="key">The key, including its scheme.</param>
    /// <param name="parameter">The decoded target on success, or its default value on failure.</param>
    /// <returns>Whether the key is non-null, canonical and accepted by this scheme.</returns>
    /// <remarks>Argument, format, overflow and parameter type mismatch exceptions indicate rejected input.
    /// Other exceptions from the parameter or decoder propagate to the caller.</remarks>
    public bool TryDecode([NotNullWhen(true)] string? key, out TParam parameter)
    {
        if (key is null)
        {
            parameter = default;
            return false;
        }

        try
        {
            parameter = Decode(key);
            return true;
        }
        catch (Exception exception) when (IsRejection(exception))
        {
            parameter = default;
            return false;
        }
    }

    // The application's parameter type and decoder reject an identifier with one of these exceptions.
    private static bool IsRejection(Exception exception)
    {
        return exception is ArgumentException or FormatException or OverflowException or ParameterTypeMismatchException;
    }

    // Reports a failure against the argument of the public method that was called.
    private TParam Decode(string key, string argument)
    {
        if (!key.StartsWith(_prefix, StringComparison.Ordinal))
        {
            throw new ArgumentException("Unexpected target scheme.", argument);
        }

        var suffix = key.AsSpan(_prefix.Length);
        if (_integer is not null)
        {
            if (!ExchangeText.TryParseId(suffix, out var id) || id > IObservationParameter.MaxIntegerId)
            {
                throw new ArgumentException("Invalid integer identifier.", argument);
            }

            var result = _integer(id);
            if (IntegerId(result, argument) == id)
            {
                return result;
            }
        }
        else
        {
            CheckText(suffix, argument);
            var result = _text!(suffix.ToString());
            if (suffix.SequenceEqual(TextId(result, argument)))
            {
                return result;
            }
        }

        throw new ArgumentException("The decoder returned another identifier.", argument);
    }

    private static ulong IntegerId(TParam parameter, string argument)
    {
        if (parameter.ParameterType != MeasurementParameterType.Integer)
        {
            throw new ArgumentException("Expected an integer identifier.", argument);
        }

        var id = parameter.GetIntegerId();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(id, IObservationParameter.MaxIntegerId, argument);
        return id;
    }

    private static ReadOnlySpan<char> TextId(TParam parameter, string argument)
    {
        if (parameter.ParameterType != MeasurementParameterType.Text)
        {
            throw new ArgumentException("Expected a text identifier.", argument);
        }

        var text = parameter.GetTextId();
        CheckText(text, argument);
        return text;
    }

    private static void CheckText(ReadOnlySpan<char> text, string argument)
    {
        if (text.Length < IObservationParameter.MinTextLength || text.Length > IObservationParameter.MaxTextLength)
        {
            throw new ArgumentException("Invalid target text length.", argument);
        }

        ExchangeText.ThrowIfUnpairedSurrogate(text, argument);
    }
}

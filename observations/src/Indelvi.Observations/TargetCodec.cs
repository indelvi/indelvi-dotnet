// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>Creates reversible, scheme-qualified target keys for assessment protocols.</summary>
public static class TargetCodec
{
    /// <summary>Uses invariant, unsigned decimal digits with no padding after the scheme.</summary>
    public static TargetCodec<TParam> Integer<TParam>(string scheme, Func<ulong, TParam> decode)
        where TParam : struct, IEquatable<TParam>, IObservationParameter
    {
        ArgumentNullException.ThrowIfNull(decode);
        return new TargetCodec<TParam>(scheme, decode, null);
    }

    /// <summary>Preserves the complete ordinal text suffix, including embedded colons.</summary>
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
    public string Encode(TParam parameter)
    {
        var key = Format(parameter);
        if (!Decode(key).Equals(parameter))
        {
            throw new ArgumentException("The target does not round-trip.", nameof(parameter));
        }

        return key;
    }

    /// <summary>Decodes a canonical key for this scheme and verifies its spelling.</summary>
    public TParam Decode(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!key.StartsWith(_prefix, StringComparison.Ordinal))
        {
            throw new ArgumentException("Unexpected target scheme.", nameof(key));
        }

        var suffix = key.AsSpan(_prefix.Length);
        TParam result;
        if (_integer is not null)
        {
            if (!ulong.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                || id > IObservationParameter.MaxIntegerId)
            {
                throw new ArgumentException("Invalid integer identifier.", nameof(key));
            }

            result = _integer(id);
        }
        else
        {
            CheckText(suffix);
            result = _text!(suffix.ToString());
        }

        if (!string.Equals(Format(result), key, StringComparison.Ordinal))
        {
            throw new ArgumentException("Noncanonical target key.", nameof(key));
        }

        return result;
    }

    private string Format(TParam parameter)
    {
        if (_integer is not null && parameter.ParameterType == MeasurementParameterType.Integer)
        {
            var id = parameter.GetIntegerId();
            ArgumentOutOfRangeException.ThrowIfGreaterThan(id, IObservationParameter.MaxIntegerId);
            return _prefix + id.ToString(CultureInfo.InvariantCulture);
        }

        if (_text is not null && parameter.ParameterType == MeasurementParameterType.Text)
        {
            var text = parameter.GetTextId();
            CheckText(text);
            return string.Concat(_prefix, text);
        }

        throw new ArgumentException("The parameter has the wrong identifier type.", nameof(parameter));
    }

    private static void CheckText(ReadOnlySpan<char> text)
    {
        if (text.Length is < IObservationParameter.MinTextLength or > IObservationParameter.MaxTextLength)
        {
            throw new ArgumentException("Invalid target text length.", nameof(text));
        }
    }
}

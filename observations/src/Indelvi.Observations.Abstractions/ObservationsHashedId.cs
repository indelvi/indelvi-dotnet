// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// Derives a repeatable identifier from a URI. Applications store these identifiers, so the calculation must
/// not change.
/// </summary>
internal static class ObservationsHashedId
{
    /// <summary>
    /// Derives an identifier from the text that <see cref="Uri.ToString"/> gives.
    /// </summary>
    public static ulong FromUri(Uri uri, ulong minimum, ulong maximum)
    {
        return FromText(uri.ToString(), minimum, maximum);
    }

    /// <summary>
    /// Derives the identifier of the equivalent <see cref="Uri"/> when <paramref name="text"/> is an absolute
    /// URI. Derives it from any other text as written.
    /// </summary>
    public static ulong FromUri(ReadOnlySpan<char> text, ulong minimum, ulong maximum)
    {
        // Unix parses a path with a leading slash as a URI, and Windows does not. Keep the path as written, so that
        // both give the same identifier. White space before the slash still gives different ones, and applications
        // store the results, so this rule must stay as it is.
        return text is not ['/', ..] && Uri.TryCreate(text.ToString(), UriKind.Absolute, out var uri)
            ? FromUri(uri, minimum, maximum)
            : FromText(text, minimum, maximum);
    }

    private static ulong FromText(ReadOnlySpan<char> text, ulong minimum, ulong maximum)
    {
        return IdentifierValue.FromParts(minimum, maximum, [], text);
    }
}

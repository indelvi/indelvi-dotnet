// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using System.Text.Unicode;

namespace Indelvi;

internal static class AssertValueText
{
    internal static void Uninitialized<T>() where T : struct, ISpanFormattable, ISpanParsable<T>
    {
        const string expected = "<uninitialized>";
        var value = default(T);
        var provider = CultureInfo.InvariantCulture;
        Assert.Equal(expected, value.ToString());
        Assert.Equal(expected, value.ToString("G", provider));
        Assert.Equal(expected, new StringBuilder().Append(value).ToString());
        Assert.Equal(expected, $"{value}");
        Assert.Equal(expected, string.Create(provider, $"{value:G}"));
        Assert.Equal(expected, string.Format(provider, "{0:G}", value));
        Assert.False(T.TryParse(expected, provider, out _));

        Span<char> chars = stackalloc char[expected.Length];
        Assert.False(value.TryFormat(chars[1..], out var written, default, provider));
        Assert.Equal(0, written);
        Assert.True(value.TryFormat(chars, out written, "G", provider));
        Assert.Equal(expected, chars[..written].ToString());

        AssertUtf8(value, expected);
    }

    private static void AssertUtf8<T>(T value, string expected)
    {
        if (value is not IUtf8SpanFormattable utf8)
        {
            return;
        }

        var provider = CultureInfo.InvariantCulture;
        Span<byte> bytes = stackalloc byte[Encoding.UTF8.GetByteCount(expected)];
        Assert.False(utf8.TryFormat(bytes[1..], out var written, default, provider));
        Assert.Equal(0, written);
        Assert.True(utf8.TryFormat(bytes, out written, "G", provider));
        Assert.Equal(expected, Encoding.UTF8.GetString(bytes[..written]));
        Assert.True(Utf8.TryWrite(bytes, provider, $"{value:g}", out written));
        Assert.Equal(expected, Encoding.UTF8.GetString(bytes[..written]));
    }

    internal delegate bool TryParseUtf8<T>(ReadOnlySpan<byte> source, out T result);

    internal delegate bool TryFormatUtf8(Span<byte> destination, out int written);

    internal static void GeneralFormat<T>(T value) where T : struct, ISpanFormattable, IUtf8SpanFormattable
    {
        var expected = value.ToString(null, null);
        Assert.Equal(expected, $"{value:G}");
        Assert.Equal(expected, $"{value:g}");
        Assert.Equal(expected, value.ToString("G", CultureInfo.InvariantCulture));
        Assert.Equal(expected, value.ToString("g", CultureInfo.InvariantCulture));
        AssertUtf8(value, expected);
    }

    // Bind method groups at the call site so this checks overload resolution on each concrete type.
    internal static void RoundTrip<T>(
        T value,
        Func<ReadOnlySpan<char>, T> parse,
        Func<ReadOnlySpan<byte>, T> parseUtf8,
        TryParseUtf8<T> tryParseUtf8,
        TryFormatUtf8 tryFormatUtf8)
        where T : struct, ISpanFormattable, IUtf8SpanParsable<T>
    {
        var text = value.ToString(null, null);
        var bytes = Encoding.UTF8.GetBytes(text);
        Assert.Equal(value, parse(text.AsSpan()));
        Assert.Equal(value, parseUtf8(bytes));
        Assert.True(tryParseUtf8(bytes, out var parsed));
        Assert.Equal(value, parsed);
        Assert.False(tryParseUtf8([], out var invalid));
        Assert.Equal(default, invalid);

        var destination = new byte[bytes.Length];
        Assert.False(tryFormatUtf8(destination.AsSpan(1), out var none));
        Assert.Equal(0, none);
        Assert.True(tryFormatUtf8(destination, out var written));
        Assert.Equal(bytes.Length, written);
        Assert.Equal(bytes, destination);
    }
}

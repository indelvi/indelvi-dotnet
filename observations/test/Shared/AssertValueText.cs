// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;

namespace Indelvi;

internal static class AssertValueText
{
    internal delegate bool TryParseUtf8<T>(ReadOnlySpan<byte> source, out T result);

    internal delegate bool TryFormatUtf8(Span<byte> destination, out int written);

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

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text;
using System.Text.Json;
using System.Text.Unicode;
using Axiotypic.Hashing;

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

        AssertDiagnosticOverloads(value, expected);
        AssertUtf8(value, expected);
    }

    private delegate bool TryFormatChars(Span<char> destination, out int written);

    private delegate bool TryFormatChars<TFormat>(Span<char> destination, out int written, TFormat format)
        where TFormat : allows ref struct;

    private static void AssertDiagnosticOverloads(object value, string expected)
    {
        // These generated overloads have no shared interface. Bind each exact signature so that
        // the implicit conversion from Span<char> to ReadOnlySpan<char> cannot hide a missing overload.
        var format = Bind<TryFormatChars>("TryFormat");
        var invariant = Bind<TryFormatChars>("TryFormatInvariant");
        var mutable = Bind<TryFormatChars<Span<char>>>("TryFormatInvariant");
        var readOnly = Bind<TryFormatChars<ReadOnlySpan<char>>>("TryFormatInvariant");

        Check(format);
        Check(invariant);
        Check((buffer, out written) => mutable(buffer, out written, ['G']));
        Check((buffer, out written) => readOnly(buffer, out written, "g"));

        if (value is IUtf8SpanFormattable)
        {
            var utf8 = Bind<TryFormatUtf8>("TryFormat");
            Span<byte> bytes = stackalloc byte[Encoding.UTF8.GetByteCount(expected)];
            Assert.False(utf8(bytes[1..], out var written));
            Assert.Equal(0, written);
            Assert.True(utf8(bytes, out written));
            Assert.Equal(expected, Encoding.UTF8.GetString(bytes[..written]));
        }

        TDelegate Bind<TDelegate>(string name) where TDelegate : Delegate
        {
            return (TDelegate)Delegate.CreateDelegate(typeof(TDelegate), value, name);
        }

        void Check(TryFormatChars tryFormat)
        {
            Span<char> buffer = stackalloc char[expected.Length];
            Assert.False(tryFormat(buffer[1..], out var written));
            Assert.Equal(0, written);
            Assert.True(tryFormat(buffer, out written));
            Assert.Equal(expected, buffer[..written]);
        }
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

    // Test a formatted value against an independent parse, including the equality available
    // to collections. Use exact-size buffers so a formatter cannot depend on extra space.
    internal static void RoundTripText<T>(T value)
        where T : struct, IEquatable<T>, ISpanFormattable, ISpanParsable<T>
    {
        var provider = CultureInfo.InvariantCulture;
        var text = value.ToString(null, provider);
        Assert.NotEmpty(text);
        Assert.Equal(text, string.Create(provider, $"{value:G}"));
        Assert.Equal(text, string.Create(provider, $"{value:g}"));
        Assert.Equal(text, value.ToString("G", provider));
        Assert.Equal(text, value.ToString("g", provider));

        var buffer = new char[text.Length];
        Assert.False(value.TryFormat(buffer.AsSpan(1), out var written, "G", provider));
        Assert.Equal(0, written);
        Assert.True(value.TryFormat(buffer, out written, "g", provider));
        Assert.Equal(text, new string(buffer, 0, written));

        Assert.True(T.TryParse(text, provider, out var fromString));
        Assert.True(T.TryParse(buffer, provider, out var fromSpan));
        Assert.Equal(value, T.Parse(text, provider));
        Assert.Equal(value, T.Parse(buffer, provider));
        Assert.Equal(value, fromString);
        Assert.Equal(value, fromSpan);
        Assert.True(fromSpan.Equals(value));
        Assert.True(value.Equals((object)fromSpan));
        Assert.Equal(value.GetHashCode(), fromSpan.GetHashCode());

        AssertUtf8(value, text);
        var restored = JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value));
        Assert.Equal(value, restored);
        AssertRepeatableHash(value, restored);
    }

    private static void AssertRepeatableHash<T>(T value, T restored)
    {
        if (value is IRepeatableHash64 original)
        {
            var copy = Assert.IsAssignableFrom<IRepeatableHash64>(restored);
            Assert.Equal(original.GetRepeatableHashCode(), copy.GetRepeatableHashCode());
        }
    }

    // Bind method groups at the call site so this checks overload resolution on each concrete type.
    internal static void RoundTrip<T>(
        T value,
        Func<ReadOnlySpan<char>, T> parse,
        Func<ReadOnlySpan<byte>, T> parseUtf8,
        TryParseUtf8<T> tryParseUtf8,
        TryFormatUtf8 tryFormatUtf8)
        where T : struct, IEquatable<T>, ISpanFormattable, ISpanParsable<T>, IUtf8SpanParsable<T>, IUtf8SpanFormattable
    {
        RoundTripText(value);
        var text = value.ToString(null, null);
        var bytes = Encoding.UTF8.GetBytes(text);
        Assert.Equal(value, parse(text.AsSpan()));
        Assert.Equal(value, parseUtf8(bytes));
        Assert.True(tryParseUtf8(bytes, out var parsed));
        Assert.Equal(value, parsed);
        Assert.False(tryParseUtf8([], out var invalid));
        Assert.Equal(default, invalid);
        _ = Assert.Throws<FormatException>(() => parseUtf8([]));
        Assert.False(tryParseUtf8([0xff], out invalid));
        Assert.Equal(default, invalid);
        _ = Assert.Throws<FormatException>(() => parseUtf8([0xff]));
        Assert.False(T.TryParse(ReadOnlySpan<char>.Empty, null, out invalid));
        Assert.Equal(default, invalid);
        _ = Assert.Throws<FormatException>(() => parse([]));

        var destination = new byte[bytes.Length];
        Assert.False(tryFormatUtf8(destination.AsSpan(1), out var none));
        Assert.Equal(0, none);
        Assert.True(tryFormatUtf8(destination, out var written));
        Assert.Equal(bytes.Length, written);
        Assert.Equal(bytes, destination);
    }
}

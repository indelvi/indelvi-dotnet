// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.Frozen;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Hashing;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Elements;

/// <summary>
/// Indicates the modality of a <see cref="Sign"/>.
/// </summary>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(JsonUtf8SpanSerializableValueConverter<SignModality, AsciiString>))]
public readonly partial struct SignModality
    : IEquatableValue<SignModality, AsciiString>,
      IEnumeratedValue<SignModality>,
      IUtf8SpanSerializable<SignModality>,
      IRepeatableHash64
{
    /// <summary>
    /// The maximum number of characters used to serialize a
    /// <see cref="SignModality"/> value.
    /// </summary>
    public static int MaxSerializedCharLength => 16;

    /// <summary>Gets whether this value is initialized and can be serialized.</summary>
    public bool IsInitialized => !_value.IsEmpty;

    /// <summary>Returns the value's text, or <c>&lt;uninitialized&gt;</c> for diagnostics if this is the default.</summary>
    public override string ToString()
    {
        return IsInitialized ? ToString(null, null) : "<uninitialized>";
    }

    /// <summary>
    /// The maximum number of bytes used to serialize a
    /// <see cref="SignModality"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 16;

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is a defined
    /// <see cref="SignModality"/> label.
    /// </summary>
    public static bool IsValidValue(AsciiString value)
    {
        return !value.IsEmpty
            && value.Length <= MaxSerializedCharLength
            && s_validValues.Contains(value);
    }

    /// <summary>
    /// Initializes a new <see cref="SignModality"/> from a <see cref="string"/>.
    /// </summary>
    /// <param name="value">The sign modality label.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a defined label.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> has a character that is not ASCII.</exception>
    public SignModality(string value) : this((AsciiString)value)
    {
    }

    private SignModality(string value, bool skipValidation) : this((AsciiString)value, skipValidation)
    {
    }

#pragma warning disable CA2225 // Operator overloads have named alternates - Parse
    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="SignModality"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a defined label.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> has a character that is not ASCII.</exception>
    public static explicit operator SignModality(string value)
#pragma warning restore CA2225 // Operator overloads have named alternates
    {
        return new(value);
    }

    /// <inheritdoc/>
    public ulong GetRepeatableHashCode()
    {
        return RepeatableHash64Provider.Default.GetRepeatableHashCode(_value);
    }

    /// <summary>
    /// A pictured sign.
    /// </summary>
    public static readonly SignModality Pictured = new("pictured", true);

    /// <summary>
    /// A spoken sign.
    /// </summary>
    public static readonly SignModality Spoken = new("spoken", true);

    /// <summary>
    /// A (visual) gesture, such as a sign language sign.
    /// </summary>
    public static readonly SignModality Gestured = new("gestured", true);

    /// <summary>
    /// A written sign.
    /// </summary>
    public static readonly SignModality Written = new("written", true);

    /// <summary>
    /// Every defined <see cref="SignModality"/> value, in the order in which the values are declared.
    /// </summary>
    public static IReadOnlyCollection<SignModality> All { get; } =
    [
        Pictured,
        Spoken,
        Gestured,
        Written,
    ];

    private static readonly FrozenSet<AsciiString> s_validValues = All.Select(x => x._value).ToFrozenSet();
}

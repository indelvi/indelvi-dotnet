// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.Frozen;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Axiotypic;
using Axiotypic.Values;
using Axiotypic.Values.Text.Json.Serialization;

namespace Indelvi.Elements;

/// <summary>
/// Identifies the communicative function of a sentence - its speech-act
/// category, such as a statement, question, command or exclamation.
/// </summary>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(JsonUtf8SpanSerializableValueConverter<SentenceFunction, AsciiString>))]
public readonly partial struct SentenceFunction
    : IEquatableValue<SentenceFunction, AsciiString>,
      IEnumeratedValue<SentenceFunction>,
      IUtf8SpanSerializable<SentenceFunction>
{
    /// <summary>
    /// The maximum number of characters used to serialize a
    /// <see cref="SentenceFunction"/> value.
    /// </summary>
    public static int MaxSerializedCharLength => 32;

    /// <summary>Gets whether this value is initialized and can be serialized.</summary>
    public bool IsInitialized => !_value.IsEmpty;

    /// <summary>Returns the value's text, or <c>&lt;uninitialized&gt;</c> for diagnostics if this is the default.</summary>
    public override string ToString()
    {
        return IsInitialized ? ToString(null, null) : "<uninitialized>";
    }

    /// <summary>
    /// The maximum number of bytes used to serialize a
    /// <see cref="SentenceFunction"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 32;

    /// <summary>
    /// Initializes a new <see cref="SentenceFunction"/> from a <see cref="string"/>.
    /// </summary>
    /// <param name="value">The sentence function label.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a defined label.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> has a character that is not ASCII.</exception>
    public SentenceFunction(string value) : this((AsciiString)value)
    {
    }

    private SentenceFunction(string value, bool skipValidation) : this((AsciiString)value, skipValidation)
    {
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is a defined
    /// <see cref="SentenceFunction"/> label.
    /// </summary>
    public static bool IsValidValue(AsciiString value)
    {
        return !value.IsEmpty
            && value.Length <= MaxSerializedCharLength
            && s_validValues.Contains(value);
    }

#pragma warning disable CA2225 // Operator overloads have named alternates - Parse
    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="SentenceFunction"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a defined label.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> has a character that is not ASCII.</exception>
    public static explicit operator SentenceFunction(string value)
#pragma warning restore CA2225 // Operator overloads have named alternates
    {
        return new(value);
    }

    /// <summary>
    /// A sentence that makes a statement - for example, "The ball is red."
    /// </summary>
    public static readonly SentenceFunction Declarative = new("declarative", true);

    /// <summary>
    /// A sentence that asks a question - for example, "Where is the ball?"
    /// </summary>
    public static readonly SentenceFunction Interrogative = new("interrogative", true);

    /// <summary>
    /// A sentence that gives a command or direction - for example, "Find the ball."
    /// </summary>
    public static readonly SentenceFunction Imperative = new("imperative", true);

    /// <summary>
    /// A sentence that expresses strong emotion - for example, "What a ball!"
    /// </summary>
    public static readonly SentenceFunction Exclamatory = new("exclamatory", true);

    /// <summary>
    /// Every defined <see cref="SentenceFunction"/> value, in the order in which the values are declared.
    /// </summary>
    public static IReadOnlyCollection<SentenceFunction> All { get; } =
    [
        Declarative,
        Interrogative,
        Imperative,
        Exclamatory,
    ];

    private static readonly FrozenSet<AsciiString> s_validValues = All.Select(x => x._value).ToFrozenSet();
}

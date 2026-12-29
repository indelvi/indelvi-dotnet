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
/// Identifies the clausal structure of a sentence - for example, simple,
/// compound, complex or compound-complex.
/// </summary>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(JsonUtf8SpanSerializableValueConverter<SentenceStructure, AsciiString>))]
public readonly partial struct SentenceStructure
    : IEquatableValue<SentenceStructure, AsciiString>,
      IEnumeratedValue<SentenceStructure>,
      IUtf8SpanSerializable<SentenceStructure>
{
    /// <summary>
    /// The maximum number of characters used to serialize a
    /// <see cref="SentenceStructure"/> value.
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
    /// <see cref="SentenceStructure"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 32;

    /// <summary>
    /// Initializes a new <see cref="SentenceStructure"/> from a <see cref="string"/>.
    /// </summary>
    /// <param name="value">The sentence structure label.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a defined label.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> has a character that is not ASCII.</exception>
    public SentenceStructure(string value) : this((AsciiString)value)
    {
    }

    private SentenceStructure(string value, bool skipValidation) : this((AsciiString)value, skipValidation)
    {
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is a defined
    /// <see cref="SentenceStructure"/> label.
    /// </summary>
    public static bool IsValidValue(AsciiString value)
    {
        return !value.IsEmpty
            && value.Length <= MaxSerializedCharLength
            && s_validValues.Contains(value);
    }

#pragma warning disable CA2225 // Operator overloads have named alternates - Parse
    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="SentenceStructure"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a defined label.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> has a character that is not ASCII.</exception>
    public static explicit operator SentenceStructure(string value)
#pragma warning restore CA2225 // Operator overloads have named alternates
    {
        return new(value);
    }

    /// <summary>
    /// A sentence consisting of a single independent clause.
    /// </summary>
    public static readonly SentenceStructure Simple = new("simple", true);

    /// <summary>
    /// A sentence consisting of two or more independent clauses joined by a
    /// coordinator or equivalent punctuation.
    /// </summary>
    public static readonly SentenceStructure Compound = new("compound", true);

    /// <summary>
    /// A sentence consisting of one independent clause and at least one
    /// dependent clause.
    /// </summary>
    public static readonly SentenceStructure Complex = new("complex", true);

    /// <summary>
    /// A sentence consisting of two or more independent clauses and at least
    /// one dependent clause.
    /// </summary>
    public static readonly SentenceStructure CompoundComplex = new("compound-complex", true);

    /// <summary>
    /// Every defined <see cref="SentenceStructure"/> value, in the order in which the values are declared.
    /// </summary>
    public static IReadOnlyCollection<SentenceStructure> All { get; } =
    [
        Simple,
        Compound,
        Complex,
        CompoundComplex,
    ];

    private static readonly FrozenSet<AsciiString> s_validValues = All.Select(x => x._value).ToFrozenSet();
}

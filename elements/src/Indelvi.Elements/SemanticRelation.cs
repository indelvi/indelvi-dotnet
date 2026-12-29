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
/// Classifies the semantic relationship between the syntactic elements of
/// a two- or three-word expression - for example, <i>agent + action</i> or
/// <i>attribute + entity</i>.
/// </summary>
/// <remarks>
/// The relations are drawn from the literature on early child language
/// acquisition and describe the meaning carried by each combination rather
/// than its syntactic shape. Most values also name a usual pattern, in the tags
/// of Universal Dependencies: <c>PROPN</c> is a proper noun and <c>PART</c> a
/// particle.
/// </remarks>
[EquatableValue(RejectDefault = true, ImplicitDowncast = false)]
[StructLayout(LayoutKind.Sequential)]
[JsonConverter(typeof(JsonUtf8SpanSerializableValueConverter<SemanticRelation, AsciiString>))]
public readonly partial struct SemanticRelation
    : IEquatableValue<SemanticRelation, AsciiString>,
      IEnumeratedValue<SemanticRelation>,
      IUtf8SpanSerializable<SemanticRelation>
{
    /// <summary>
    /// The maximum number of characters used to serialize a
    /// <see cref="SemanticRelation"/> value.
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
    /// <see cref="SemanticRelation"/> value in UTF-8.
    /// </summary>
    public static int MaxSerializedByteLength => 32;

    /// <summary>
    /// Initializes a new <see cref="SemanticRelation"/> from a <see cref="string"/>.
    /// </summary>
    /// <param name="value">The semantic relation label.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a defined label.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> has a character that is not ASCII.</exception>
    public SemanticRelation(string value) : this((AsciiString)value)
    {
    }

    private SemanticRelation(string value, bool skipValidation) : this((AsciiString)value, skipValidation)
    {
    }

    /// <summary>
    /// Returns <see langword="true"/> if <paramref name="value"/> is a defined
    /// <see cref="SemanticRelation"/> label.
    /// </summary>
    public static bool IsValidValue(AsciiString value)
    {
        return !value.IsEmpty
            && value.Length <= MaxSerializedCharLength
            && s_validValues.Contains(value);
    }

#pragma warning disable CA2225 // Operator overloads have named alternates - Parse
    /// <summary>
    /// Converts a <see cref="string"/> to a <see cref="SemanticRelation"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not a defined label.</exception>
    /// <exception cref="FormatException"><paramref name="value"/> has a character that is not ASCII.</exception>
    public static explicit operator SemanticRelation(string value)
#pragma warning restore CA2225 // Operator overloads have named alternates
    {
        return new(value);
    }

    /// <summary>
    /// Indicates a <b>noun + verb</b> <c>[(NOUN|PROPN)+VERB]</c> (agent + action)
    /// construction - for example "dog bark", "baby eat".
    /// </summary>
    public static readonly SemanticRelation AgentAction = new("agent-action", true);

    /// <summary>
    /// Indicates a <b>verb + noun</b> <c>[VERB+(NOUN|PROPN)]</c> (action + object)
    /// construction - for example "throw ball", "drink juice", "washing cat".
    /// </summary>
    public static readonly SemanticRelation ActionObject = new("action-object", true);

    /// <summary>
    /// Indicates a <b>noun + noun</b> <c>[(NOUN|PROPN)+NOUN]</c> (agent + object)
    /// construction - for example "daddy toy" (daddy get the toy),
    /// "baby ball" (give the baby the ball).
    /// </summary>
    public static readonly SemanticRelation AgentObject = new("agent-object", true);

    /// <summary>
    /// Indicates a <b>noun + possessive + noun</b> <c>[NOUN+PART+NOUN]</c> (possessive)
    /// construction, whose possessive ending may be left out - for example "daddy car"
    /// (daddy's car), "dog bowl" (dog's bowl).
    /// </summary>
    public static readonly SemanticRelation PossessorPossession = new("possessor-possession", true);

    /// <summary>
    /// Indicates an <b>adjective + noun</b> or <b>noun + adjective</b>
    /// <c>[ADJ+NOUN|NOUN+ADJ]</c> (descriptive) construction - for example
    /// "big truck", "blue ball", "dog wet", "shoe dirty".
    /// </summary>
    public static readonly SemanticRelation AttributeEntity = new("attribute-entity", true);

    /// <summary>
    /// Indicates a <b>verb + noun</b> <c>[VERB+NOUN]</c> (action + location)
    /// construction - for example "sit chair", "sleep bed".
    /// </summary>
    public static readonly SemanticRelation ActionLocation = new("action-location", true);

    /// <summary>
    /// Indicates a <b>noun + noun</b> <c>[NOUN+NOUN]</c> (entity + location)
    /// construction - for example "bear bed", "baby chair".
    /// </summary>
    public static readonly SemanticRelation EntityLocation = new("entity-location", true);

    /// <summary>
    /// Indicates a <b>verb + adverb</b> <c>[VERB+ADV]</c> (temporal)
    /// construction - for example "eat later".
    /// </summary>
    public static readonly SemanticRelation Temporal = new("temporal", true);

    /// <summary>
    /// Indicates a <b>number + noun</b> <c>[NUM+NOUN]</c> (quantitative)
    /// construction - for example "two balls", "three bags".
    /// </summary>
    public static readonly SemanticRelation Quantitative = new("quantitative", true);

    /// <summary>
    /// Indicates a <b>noun + noun</b> <c>[NOUN+NOUN]</c> construction where the
    /// two nouns are not in a possessive relationship but are commonly associated
    /// with each other - for example "sock shoe", "bowl spoon".
    /// </summary>
    public static readonly SemanticRelation Conjunctive = new("conjunctive", true);

    /// <summary>
    /// Indicates a <b>determiner + noun</b> <c>[DET+NOUN]</c> (existence)
    /// construction - for example "that ball", "this toy".
    /// </summary>
    public static readonly SemanticRelation DemonstrativeEntity = new("demonstrative-entity", true);

    /// <summary>
    /// Indicates a <b>determiner or adjective + noun</b> <c>[(DET|ADJ)+NOUN]</c> (recurrence)
    /// construction that expresses the idea of repetition or something happening
    /// again - for example "another ball", "more juice".
    /// </summary>
    public static readonly SemanticRelation Recurrence = new("recurrence", true);

    /// <summary>
    /// Indicates the non-existence, denial or rejection of an object or action - for
    /// example "no ball", "no juice", "no eat", "all gone", "no more".
    /// </summary>
    public static readonly SemanticRelation NonExistence = new("non-existence", true);

    /// <summary>
    /// Indicates a <b>noun + verb + noun</b> <c>[(NOUN|PROPN)+VERB+(NOUN|PROPN)]</c>
    /// (agent + action + object) construction - for example "dog chase cat",
    /// "baby eat food".
    /// </summary>
    public static readonly SemanticRelation AgentActionObject = new("agent-action-object", true);

    /// <summary>
    /// Indicates a <b>noun + verb + noun</b>
    /// <c>[(NOUN|PROPN)+VERB+NOUN]</c> (agent + action + location)
    /// construction - for example "baby sit chair".
    /// </summary>
    public static readonly SemanticRelation AgentActionLocation = new("agent-action-location", true);

    /// <summary>
    /// Indicates a <b>verb + noun + noun</b>
    /// <c>[VERB+NOUN+NOUN]</c> (action + object + location)
    /// construction - for example "put ball box".
    /// </summary>
    public static readonly SemanticRelation ActionObjectLocation = new("action-object-location", true);

    /// <summary>
    /// Every defined <see cref="SemanticRelation"/> value, in the order in which the values are declared.
    /// </summary>
    public static IReadOnlyCollection<SemanticRelation> All { get; } =
    [
        AgentAction,
        ActionObject,
        AgentObject,
        PossessorPossession,
        AttributeEntity,
        ActionLocation,
        EntityLocation,
        Temporal,
        Quantitative,
        Conjunctive,
        DemonstrativeEntity,
        Recurrence,
        NonExistence,
        AgentActionObject,
        AgentActionLocation,
        ActionObjectLocation,
    ];

    private static readonly FrozenSet<AsciiString> s_validValues = All.Select(x => x._value).ToFrozenSet();
}

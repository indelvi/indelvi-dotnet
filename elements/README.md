# Elements

Identifiers and labels for words, sentences, checklist items and signs, and the shapes of observations about them.

Both packages target .NET 11. They have the same version as Indelvi's other packages and are released with them to
Indelvi's public feed, `https://f.feedz.io/indelvi/indelvi-dotnet/nuget/index.json`, which needs no
credentials. Their Axiotypic dependencies come from Axiotypic's public feed,
`https://f.feedz.io/axiotypic/axiotypic-dotnet/nuget/index.json`. Both use the `Indelvi.Elements` namespace. The JSON
converters for `Sign` and `WordText` are in `Indelvi.Elements.Serialization`.

| Package | When to use it |
| --- | --- |
| `Indelvi.Elements` | Identify and label words, sentences, checklist items and signs. Depends on `Indelvi.Observations.Abstractions`, so that an observation can record an item. |
| `Indelvi.Elements.Observations` | Record ratings and binary answers about a speech sound, word, sentence or checklist item as compact JSON. Depends on `Indelvi.Elements`, `Indelvi.Observations` and `Indelvi.Speech`. |

| Type | What it holds |
| --- | --- |
| `WordMeaningId` | One meaning of a word, from a label, a part of speech and an optional treebank tag |
| `WordId` | A word in one language with one meaning |
| `SentenceMeaningId` | One meaning of a sentence, from its definition |
| `SentenceId` | A sentence in one language with one meaning |
| `ChecklistItemId` | An item on a checklist, from a reference that the checklist gives it |
| `TranscriptionId` | A transcription, with a number that the application chooses |
| `WordText` | The characters of a word, or a template such as `{{child_name}}` |
| `Sign` | A word and its `SignModality`: spoken, gestured, pictured or written |
| `SemanticRelation` | How the parts of a two- or three-word expression relate, such as `agent-action` |
| `SentenceFunction` | Declarative, interrogative, imperative or exclamatory |
| `SentenceStructure` | Simple, compound, complex or compound-complex |

## Identify a word

An identifier is a number from 100000000001 to 999999999999. The library derives it from the content, so every
application gives the same word the same identifier without a shared database. The exception is `TranscriptionId`. The
library does not derive one, so the application chooses the number.

```csharp
using System;
using Axiotypic.Globalization;
using Axiotypic;
using Indelvi.Elements;

var meaning = WordMeaningId.FromWordMeaning("run", (AsciiString)"VERB");
var word = WordText.CreateNew("run").GetId(meaning, LanguageTag.FromString("en-GB"));
var item = ChecklistItemId.FromReference("example_item_9GSf2sLTgvBFbCYHm5Rq");

Console.WriteLine(meaning); // 334926270592
Console.WriteLine(word); // 819665079228
Console.WriteLine(item); // 965675051366
```

- **The calculation preserves case and spelling.** It uses the exact word and meaning and the standard form of the
  language tag. It treats `en-GB` and `en-gb` alike and distinguishes both from `en`.
- **Two items can share an identifier.** Check for it when you add an item. The chance that it happens by accident
  somewhere in a collection is about 0.006% for 10,000 items, 0.6% for 100,000 and 43% for a million.
- **Some pairs always share an identifier.** The library joins the parts of an item with nothing between them, so "cats"
  in `en` and "cat" in `sen` become the same characters. If they have the same meaning, they always share an
  identifier. The chances above do not include such pairs.
- **Different kinds can share a number.** A word and a sentence can both be 334926270592, so store the kind of item too.
  C# does not compile `==` between a `WordId` and a `SentenceId`.

Applications store these identifiers, so later versions will derive them in the same way. There is one exception, for
identifiers that [version 0.3.0-preview.3](#language-tags) derived.

## Record an observation of a word

`LanguageObservationShapes` has 16 shapes: `Binary`, `BehaviorFrequency`, `SpeechClarity` and `Completeness`, each for a
`SpeechSound`, `WordId`, `SentenceId` and `ChecklistItemId`.

```csharp
using System;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Elements;
using Indelvi.Observations;

var clarity = new Measure<SpeechClarity, WordId>(
    new Uri("https://example.org/measures/word-clarity"),
    MeasurementLevel.Ordinal,
    "Word clarity",
    "How clearly the participant says the word.");

Observation observation = Observation.Create(clarity, new WordId(819665079228), SpeechClarity.Clear);

var options = LanguageObservationShapes.CreateJsonOptions(new DefaultJsonTypeInfoResolver());
var json = JsonSerializer.Serialize(observation, options);

if (JsonSerializer.Deserialize<Observation>(json, options) is Observation<SpeechClarity, WordId> restored)
{
    Console.WriteLine(restored.Parameter); // 819665079228
    Console.WriteLine(restored.Value == SpeechClarity.Clear); // True
}
```

`CreateJsonOptions` rejects duplicate properties and lets older records omit optional fields. It uses your resolver
first and fills in missing metadata for the language shapes. Reuse the options for subsequent calls.

For a trimmed or native AOT application, declare `Observation` and `Measure` in your own generated context. Pass it to
`CreateJsonOptions` and take the type information from the returned options.

```csharp
var options = LanguageObservationShapes.CreateJsonOptions(MyContext.Default);
var json = JsonSerializer.Serialize(observation, options.GetTypeInfo(typeof(Observation)));
```

To find stored observations of one word, filter by its number and by the measure types from
`LanguageObservationShapes.Registry.ForParameter<WordId>()`. The number alone can also match a sentence or a checklist
item.

## Store and serialize

Identifiers are JSON numbers. Words, signs and labels are JSON strings. `ToString` returns the same text without
JSON's quotation marks and escapes. For an integer column, use `ToInt64` and `FromInt64`. An identifier does not become
a number unless you ask for it, with `ToInt64`, `ToUInt64` or a cast.

For an uninitialized identifier, word or label, such as `default(WordId)`, `ToString`, interpolation and
all overloads of `TryFormat` and `TryFormatInvariant` display `<uninitialized>`.
Labels preserve their case with the general formats `G` and `g`. Check `IsInitialized` before storing
a value. Writing an uninitialized value or dictionary key as JSON throws `InvalidOperationException`.

For an uninitialized identifier, `ToInt64()`, `ToUInt64()` and a cast to `long` return
zero. A cast to `ulong` throws `InvalidOperationException`. Both `FromInt64` and `FromUInt64` refuse zero.
Use `TryFromInt64` or `TryFromUInt64` to test a number before accepting it. Both return `false`
and set the output identifier to its default when the number is outside the valid range.

`Sign.Empty` is a valid sign with no modality or word. It serializes as the empty JSON string `""`.

A `WordText` has at most 32 UTF-16 characters. An accent or vowel sign can be a separate character, as in many Hindi and
Thai words, and counts toward the limit. A letter or mark beyond U+FFFF counts as two. The type's documentation has the
full rule.

For a new word or template, use `WordText.CreateNew(text)` or `WordText.TryCreateNew(text, out var word)`.
Both call `string.Normalize()` before checking the length and the rules for new words. Normalization can make text
shorter or longer. Both methods reject line breaks and half of a surrogate pair. `TryCreateNew` returns `false`
for invalid or null input. `WordText.IsValidNewValue` checks the text exactly as supplied.

Normalization needs .NET's globalization data. In
[invariant globalization mode](https://learn.microsoft.com/dotnet/core/runtime-config/globalization#invariant-mode),
which its Alpine container images turn on, `Normalize` leaves a letter and a separate accent unchanged.

For stored words, use the constructor, `Parse`, `TryParse` or the JSON converter. They preserve the characters,
including line breaks. A single "é" and an "e" followed by a separate accent give different words and different
identifiers, so normalizing stored text could change its identifier.

## Upgrade from 0.8.0

Upgrade all Indelvi packages together, update any direct Axiotypic references to `0.28.0` and rebuild.

`WordText` no longer implements `ISpanSerializableValue<WordText, CharSequence>`, because [Axiotypic 0.28.0](https://github.com/axiotypic/axiotypic-dotnet/releases/tag/v0.28.0)
removed that interface. Its own members have not changed, and stored words and JSON stay the same. In a
generic constraint, use `IValue<WordText, CharSequence>`.

## Upgrade from 0.7.0

Upgrade all Indelvi packages together, update any direct Axiotypic references to `0.27.0` and rebuild.

Use `IsInitialized` to detect a missing identifier, word or label. The two-argument character
overload of `TryFormat` and all overloads of `TryFormatInvariant` now write `<uninitialized>`.
JSON writes still reject uninitialized values and dictionary keys.

## Upgrade from 0.6.0

Upgrade all Indelvi packages together and update any direct Axiotypic references to `0.26.0`.
Rebuild and redeploy every application and library that generates JSON metadata, including any
library that supplies a `JsonSerializerContext` to other applications.

Remove explicit registrations of Axiotypic's `JsonSpanSerializableValueConverter` for `WordText` and
`JsonUtf8SpanSerializableValueConverter` for `SignModality`, `SemanticRelation`, `SentenceFunction` and
`SentenceStructure`. Let each type select its own converter. An old context or converter can write
`"<uninitialized>"` for a default word or label. The reader cannot restore that value.

Before resuming writes, check that stored words and labels still round-trip and that writing an
uninitialized value or dictionary key throws `InvalidOperationException`. If you record observations,
also follow the
[Observations upgrade steps](https://github.com/indelvi/indelvi-dotnet/blob/main/observations/README.md#upgrade-from-060).

## Upgrade from 0.4.0

Rebuild callers that compare words with other kinds of text or convert words and labels implicitly.

Use `==` and `!=` between two `WordText` values. Either side can be `default`. To compare a word with a
`string`, `CharSequence` or `TokenText`, use `word.Equals(text)` or `!word.Equals(text)`. The comparison is ordinal
unless you supply a `StringComparison`. A null string never matches. For a token, call `word.Equals(token)` so the
compiler selects the text comparison. Calling `token.Equals(word)` can select `Equals(object)` and return false.

The following conversions now require a cast. Check `IsInitialized` before using one on a value that could be
`default`. Converting an uninitialized value throws `InvalidOperationException`.

| Source | Expression |
| --- | --- |
| `WordText` | `(CharSequence)word` or `(TokenText)word` |
| `SemanticRelation`, `SentenceFunction`, `SentenceStructure` or `SignModality` | `(AsciiString)label` |

To read a word's characters without a cast, use `word.Value` or `word.Span`. Both are empty for an uninitialized word.
With Axiotypic `0.24.0`, `word.TryGetValue(out var characters)` returns `false` for an uninitialized word
and supplies the `CharSequence` for an initialized one.

## Upgrade from 0.3.0

Up to version 0.3.0, these packages were `Indelvi.Language` and `Indelvi.Language.Observations`. The old packages stay
on the feed, but releases from 0.4.0 do not include them. To move to the new ones:

1. **Replace the package references.** Refer to `Indelvi.Elements` and `Indelvi.Elements.Observations`, and upgrade
   every other Indelvi package to the same version.
2. **Replace the namespaces.** `Indelvi.Language` is now `Indelvi.Elements`, and `Indelvi.Language.Serialization` is
   now `Indelvi.Elements.Serialization`. The `Axiotypic.Language.Annotations` namespace keeps its name.
3. **Check that nothing still brings in the old packages.** NuGet treats old and new as unrelated, so a project can end
   up with both. Then a `WordId` from one is a different type from a `WordId` from the other. Any library that you use
   must move to the new packages too.
4. **Update word comparisons and text conversions.** Follow the [0.4.0 upgrade steps](#upgrade-from-040).

Stored identifiers, observations and other JSON do not change.

## Upgrade from 0.3.0-preview.3

Upgrade every Indelvi package at the same time. If you replace only `Indelvi.Language` with `Indelvi.Elements`, NuGet
upgrades `Indelvi.Observations.Abstractions` too, but leaves the other packages as they are. `Indelvi.Observations` and
`Indelvi.Observations.EntityFrameworkCore` at version 0.3.0-preview.3 call conversions that the abstractions no longer
have. Your code still compiles, but `GetRepeatableHashCode` on an observation and the EF Core converters of observation
and measure identifiers throw `MissingMethodException`.

The packages need Axiotypic 0.21.0 or later. `AsciiString` and `CharSequence` moved to the `Axiotypic` namespace, in the
`Axiotypic.Core` package. The [observations README](../observations/README.md#axiotypic-0210) says more.

### Conversions to a number

In version 0.3.0-preview.3, C# converted an identifier to a `long` or `ulong` wherever a number was expected. Now code
such as `long number = id` or `id == 819665079228` does not compile. Use `id.ToInt64()`, or compare with another
identifier of the same type.

The compiler does not find every case. A method that accepts any `object` as well as a number still compiles, but it now
receives the identifier and not its number. Look for calls such as these, and pass `id.ToInt64()` instead:

- `Convert.ToInt64(id)`, and the other methods of `Convert` that return a number, throw `InvalidCastException`.
- `number.Equals(id)` is always false.
- `number.CompareTo(id)` throws `ArgumentException`.
- `Array.IndexOf(numbers, id)` always returns -1.
- `StringBuilder.Append(id)` now appends `<uninitialized>` for an uninitialized identifier.
  Use `id.ToInt64()` if the diagnostic needs a numeric zero.

### Language tags

Version 0.3.0-preview.3 used the characters of a language tag as they were. A word or sentence now has a different
identifier if its tag was not in the standard form, such as `en-gb` rather than `en-GB`. An observation with the old
identifier still reads without an error, but a search for the new identifier misses it.

`LanguageTag.ToStringFormatted` returns the standard form. If all your stored tags already match it exactly, including
case, nothing changes. Otherwise, update the stored identifiers:

1. **Map each old identifier to its new one.** Start from your stored words and sentences, because the number alone does
   not say what it came from. Derive each new identifier from the item's meaning, text and language. Keep one map for
   words and another for sentences.
2. **Look for old identifiers that map to the same new one.** This is right for a word that you stored under both `en-GB`
   and `en-gb`. Make sure that it does not join two different words.
3. **Update the items and everything that refers to them together.** Replace each old number once, because a new
   identifier can equal another item's old one.
4. **In stored observations, check the measure type first.** Change the parameter, `p`, only where the measure type, `d`,
   is in `LanguageObservationShapes.Registry.ForParameter<WordId>()` for words, or `ForParameter<SentenceId>()` for
   sentences. The same number with another measure type can be a checklist item.

### New words

`WordText` now accepts words with separate accents or vowel signs and letters beyond U+FFFF. Version 0.3.0-preview.3
refuses them, and it throws when it reads one from JSON. Update every application that reads your words before you store
these.

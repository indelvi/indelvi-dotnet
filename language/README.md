# Language

Identifiers and labels for words, sentences, checklist items and signs, and the shapes of observations about them.

Both packages target .NET 11. They have the same version as Indelvi's other packages and are released with them to
Indelvi's public feed, `https://f.feedz.io/indelvi/indelvi-dotnet/nuget/index.json`, which needs no
credentials. Their Axiotypic dependencies come from Axiotypic's public feed,
`https://f.feedz.io/axiotypic/axiotypic-dotnet/nuget/index.json`. Both use the `Indelvi.Language` namespace.

| Package | When to use it |
| --- | --- |
| `Indelvi.Language` | Identify and label words, sentences, checklist items and signs. Depends on `Indelvi.Observations.Abstractions`, so that an observation can record an item. |
| `Indelvi.Language.Observations` | Record ratings and binary answers about a speech sound, word, sentence or checklist item as compact JSON. Depends on `Indelvi.Observations` and `Indelvi.Speech`. |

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
application gives the same word the same identifier without a shared database.

```csharp
using System;
using Axiotypic.Globalization;
using Axiotypic.Values.Primitives;
using Indelvi.Language;

var meaning = WordMeaningId.FromWordMeaning("run", (AsciiString)"VERB", null);
var word = new WordText("run").GetId(meaning, LanguageTag.FromString("en-GB"));
var item = ChecklistItemId.FromReference("example_item_9GSf2sLTgvBFbCYHm5Rq");

Console.WriteLine(meaning); // 334926270592
Console.WriteLine(word); // 819665079228
Console.WriteLine(item); // 965675051366
```

- **The content is exact.** A change of case, spelling, language tag or meaning gives another identifier.
- **Two items can share an identifier.** This is rare, but check for it when you add an item to a collection.
- **Different kinds can share a number.** A word and a sentence can both be 334926270592, so store the kind of item too.

Applications store these identifiers, so later versions will derive them in the same way.

## Record an observation of a word

`LanguageObservationShapes` has 16 shapes: `Binary`, `BehaviorFrequency`, `SpeechClarity` and `Completeness`, each for a
`SpeechSound`, `WordId`, `SentenceId` and `ChecklistItemId`.

```csharp
using System;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Language;
using Indelvi.Observations;

var clarity = new Measure<SpeechClarity, WordId>(
    new Uri("https://example.org/measures/word-clarity"),
    MeasurementLevel.Ordinal,
    "Word clarity",
    "How clearly the participant says the word.");

Observation observation = Observation.Create(clarity, new WordId(819665079228), SpeechClarity.Clear);

var options = LanguageObservationShapes.Registry.CreateJsonOptions(new DefaultJsonTypeInfoResolver());
var json = JsonSerializer.Serialize(observation, options);

if (JsonSerializer.Deserialize<Observation>(json, options) is Observation<SpeechClarity, WordId> restored)
{
    Console.WriteLine(restored.Parameter); // 819665079228
    Console.WriteLine(restored.Value == SpeechClarity.Clear); // True
}
```

For a trimmed or native AOT application, combine your own generated context with the package's metadata, and serialize
through the options:

```csharp
var resolver = JsonTypeInfoResolver.Combine(MyContext.Default, LanguageObservationShapes.TypeInfoResolver);
var options = LanguageObservationShapes.Registry.CreateJsonOptions(resolver);
var json = JsonSerializer.Serialize(observation, options.GetTypeInfo(typeof(Observation)));
```

To find stored observations of one word, filter by its number and by the measure types from
`LanguageObservationShapes.Registry.ForParameter<WordId>()`. The number alone can also match a sentence or a checklist
item.

## Store and serialize

Identifiers are JSON numbers. Words, signs and labels are JSON strings. `ToString` returns the same text without the
quotation marks. For an integer column, use `ToInt64` and `FromInt64`.

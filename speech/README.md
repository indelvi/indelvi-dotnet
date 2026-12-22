# Speech

Symbols, sounds and transcriptions in the International Phonetic Alphabet (IPA), and the phonemes of English.

`Indelvi.Speech` targets .NET 11. It has the same version as Indelvi's other packages and is released with them to
Indelvi's public feed, `https://f.feedz.io/indelvi/indelvi-dotnet/nuget/index.json`, which needs no
credentials. Its Axiotypic dependencies come from Axiotypic's public feed,
`https://f.feedz.io/axiotypic/axiotypic-dotnet/nuget/index.json`. It also depends on
`Indelvi.Observations.Abstractions`, so that an observation can record a sound.

| Type | What it holds |
| --- | --- |
| `SpeechSymbol` | One IPA character: a consonant, a vowel, a diacritic or a mark such as stress |
| `SpeechSymbolSequence` | Symbols in order, with searches that can ignore stress, length and diacritics |
| `SpeechSound` | One sound, of one to eight symbols, such as `t͡ʃ` |
| `SpeechTranscription` | A sequence and its notation: `[phonetic]`, `/phonemic/`, `{prosodic}` and others |
| `Phoneme` | A language, the sound that stands for the phoneme and the other ways to pronounce it |
| `Phonemes.English` | The 26 consonants and 24 vowels of English, named by common spellings such as `ch` |

## Read a transcription

```csharp
using System;
using System.Globalization;
using Indelvi.Speech;

var kitten = SpeechTranscription.Parse("/ˈkɪtən/", CultureInfo.InvariantCulture);
var first = kitten.Symbols.GetInitialSound();

Console.WriteLine(kitten.Notation); // Phonemic
Console.WriteLine(first); // k
Console.WriteLine(first == SpeechSound.VoicelessVelarPlosive); // True
Console.WriteLine(Phonemes.English.k.IsMatch(first)); // True

// Compare the consonants and vowels, and ignore the stress mark.
var ignoreMarks = SpeechSymbolSequenceComparison.ConsonantsAndVowels;
Console.WriteLine(kitten.Symbols.Equals("kɪtən", ignoreMarks)); // True
```

`GetInitialSound` joins two vowels into a diphthong. It joins consonants only in an affricate: `tʃ`, `dʒ`, or a
plosive and a fricative with a tie bar, such as `t͡s`.

## Accepted characters

The types accept the 161 characters in `SpeechSymbol.StrictIpa`, which gives each symbol one encoding.
Two rules can surprise you:

- **The letter g.** IPA uses `ɡ` (U+0261), not the `g` on a keyboard (U+0067), so parsing `g` fails.
  To accept `g`, `'` and `!` from a keyboard, convert each character with `SpeechSymbol.TryCreate` and
  `SpeechSymbolComparison.Permissive`.
- **Letters with accents.** Parsing splits a combined character that is not in the set. `ĩ` (U+0129) becomes `i`
  and a combining tilde, and is written that way. .NET cannot split characters in
  [invariant globalization mode](https://learn.microsoft.com/dotnet/core/runtime-config/globalization#invariant-mode),
  which its Alpine container images turn on, so parsing `ĩ` fails there. Text that is already split works
  everywhere.

## Store and serialize

Sequences, sounds and transcriptions are JSON strings. `ToString` returns the same text, for a database
column. Applications store this text, so later versions will keep it the same.

```csharp
using System.Text.Json;
using Indelvi.Speech;

var json = JsonSerializer.Serialize(Phonemes.English.p);
// {"language":"en","abstraction":"p","allophones":["p\u02B0"]}
```

`SpeechSymbol` has no JSON converter. Serialize a sequence or a sound instead.

## Record an observation of a sound

A `SpeechSound` can be the parameter of an observation. Its text identifies it. This example also needs the
`Indelvi.Observations` package.

```csharp
using System;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Indelvi.Observations;
using Indelvi.Speech;

var clarity = new Measure<SpeechClarity, SpeechSound>(
    new Uri("https://example.org/measures/sound-clarity"),
    MeasurementLevel.Ordinal,
    "Sound clarity",
    "How clearly the participant says the sound.");

Observation observation = Observation.Create(clarity, SpeechSound.VoicelessPostalveolarFricative, SpeechClarity.Clear);

var shape = ObservationShape.Create<SpeechClarity, SpeechSound>(MeasureType.SpeechClaritySpeechSound);
var registry = ObservationShapeRegistry.Default.WithShapes([shape]);
var options = registry.CreateJsonOptions(new DefaultJsonTypeInfoResolver());
var json = JsonSerializer.Serialize(observation, options);
```

## Sources

The character sets and the names of their characters are adapted from
[The Unicode Cookbook for Linguists](https://github.com/unicode-cookbook/cookbook) by Steven Moran and Michael
Cysouw, under the [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/) license.
The package includes the notice in `THIRD-PARTY-NOTICES.txt`. Indelvi licenses the code under the MIT license.

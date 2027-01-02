# Speech

Symbols, sounds and transcriptions in the International Phonetic Alphabet (IPA), and the phonemes of English.

Both packages target .NET 11. They have the same version as Indelvi's other packages and are released with them to
Indelvi's public feed, `https://f.feedz.io/indelvi/indelvi-dotnet/nuget/index.json`, which needs no
credentials. Their Axiotypic dependencies come from Axiotypic's public feed,
`https://f.feedz.io/axiotypic/axiotypic-dotnet/nuget/index.json`.

| Package | When to use it |
| --- | --- |
| `Indelvi.Speech` | Read, compare and store sounds and transcriptions. Depends on `Indelvi.Observations.Abstractions`, so that an observation can record a sound. |
| `Indelvi.Speech.EntityFrameworkCore` | Map sounds and transcriptions to database columns with EF Core. |

`Indelvi.Speech` has these types:

| Type | What it holds |
| --- | --- |
| `SpeechSymbol` | One IPA character: a consonant, a vowel, a diacritic or a mark such as stress |
| `SpeechSymbolSequence` | Symbols in order, with searches that can ignore stress, length and diacritics |
| `SpeechSound` | One sound, of one to eight symbols, such as `t͡ʃ` |
| `SpeechTranscription` | A sequence and its notation: `[phonetic]`, `/phonemic/`, `{prosodic}` and others |
| `Phoneme` | A language, the sound that stands for the phoneme and the other ways to pronounce it |
| `Phonemes.English` | 26 consonants and 24 vowels across English accents, named by common spellings such as `ch` |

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

`GetInitialSound` joins two vowels into a diphthong. It joins consonants only in `tʃ` and `dʒ`, or when a tie bar joins
them, as in `t͡s` and `k͡p`. It returns `SpeechSound.Empty` if the sequence has no consonant or vowel.

The space character is a word break. Both `SpeechSound.IsConsonant(" ")` and `SpeechSound.IsVowel(" ")`
return `false`. For the sound /x/ in ⟨loch⟩, `Phonemes.English.Kh` is an ASCII spelling of `Phonemes.English.k͟h`.

## Accepted characters

Parsing accepts the 161 characters in `SpeechSymbol.StrictIpa`. The set gives each symbol one encoding, except that
global rise and global fall have two arrows each. Use these members of `SpeechSymbol` to check the input.

| Set | Test | Examples |
| --- | --- | --- |
| `StrictIpa` | `IsStrictIpaSymbol` or `AllStrictIpa` | `k`, `ɡ` |
| `AlternativeIpa` | `AlternativeIpa.Contains` | `g` |
| `RecognizedIpa` | `IsRecognizedIpaSymbol` or `AllRecognizedIpa` | Both sets together |

The older name `ValidIpa` refers only to the alternatives. The older tests `IsValidIpaSymbol` and `AllValidIpa`
check both sets. The constructor and `IsValidValue` accept only strict symbols.

Three rules can surprise you.

- **The letter g.** IPA uses `ɡ` (U+0261), not the `g` on a keyboard (U+0067), so parsing `g` fails.
  To accept `g`, `'` and `!` from a keyboard, convert each character with `SpeechSymbol.TryCreate` and
  `SpeechSymbolComparison.Permissive`.
- **Letters with accents.** Parsing splits a combined character that is not in the set. `ĩ` (U+0129) becomes `i`
  and a combining tilde, and is written that way. .NET cannot split characters in
  [invariant globalization mode](https://learn.microsoft.com/dotnet/core/runtime-config/globalization#invariant-mode),
  which its Alpine container images turn on, so parsing `ĩ` fails there. Text that is already split works
  everywhere, except a `c` with another mark before its cedilla. `é` fails everywhere, because the set writes a
  high tone as `˦` and not as an accent.
- **Characters that join two symbols.** `ɚ`, `ɝ`, `ɫ`, `ʧ` and `ʤ` are not in the set. Write `ə˞`, `ɜ˞`, `l̴`, `t͡ʃ`
  and `d͡ʒ`.

When the text needs Unicode normalization, parsing rejects runs of more than 30 combining marks to bound the
cost of reordering them. This limit does not apply to text already in strict IPA.

## Store and serialize

Symbols, sequences, sounds and transcriptions are JSON strings. For values that round-trip, `ToString`
returns the same text for a database column. Applications store this text, so later versions will keep it the same.

```csharp
using System.Text.Json;
using Indelvi.Speech;

var json = JsonSerializer.Serialize(Phonemes.English.p);
// {"language":"en","abstraction":"p","allophones":["p\u02B0"]}
```

The JSON writer throws `JsonException` if reading the text would fail or change the value.
This also applies to dictionary keys. To check before
saving a symbol, sequence, sound or transcription, use `SpeechStorage.CanRoundTripJson(value)`. Use
`SpeechStorage.CanRoundTripText(value)` for plain text.

In JSON, a sequence or transcription can have up to 16,384 symbols, which is `SpeechSymbolSequence.MaxJsonLength`.
Reading or writing a longer one throws `JsonException`. On input the converter also limits the decoded text to
32,768 characters for a sequence or 32,770 for a transcription, including delimiters and surrounding whitespace.
These JSON limits do not apply to `Parse` or `ToString`.

## Upgrade from 0.8.0

Upgrade all Indelvi packages together, update any direct Axiotypic references to `0.28.0` and rebuild.

No API of this library changes, and stored values and JSON stay the same. [Axiotypic 0.28.0](https://github.com/axiotypic/axiotypic-dotnet/releases/tag/v0.28.0)
renames some collection types and removes some interfaces, so check any code that uses Axiotypic directly.

## Upgrade from 0.7.0

Upgrade all Indelvi packages together, update any direct Axiotypic references to `0.27.0` and rebuild.

For `default(SpeechSymbol)`, `ToString`, interpolation and all overloads of `TryFormat` and
`TryFormatInvariant` display `<uninitialized>`. Use `IsInitialized` to detect a missing symbol.

## Upgrade from 0.6.0

Upgrade all Indelvi packages together and update any direct Axiotypic references to `0.26.0`.
Rebuild consumers that converted a `SpeechSymbol` to `char`, `int` or `uint` implicitly.
Use `(char)symbol` for the character and `symbol.ToInt32()` or `symbol.ToUInt32()` for the Unicode code point.
The casts and numeric methods throw `InvalidOperationException` for an uninitialized symbol.
Use `symbol.TryGetValue(out var character)` when the symbol might be uninitialized.
The `Value` property still returns `'\0'` in that case.

## Upgrade from 0.4.0

Rebuild consumers that converted a `SpeechSymbol` to a `SpeechSound` implicitly. Replace assignments such as
`SpeechSound sound = symbol;` and implicit conversions in method arguments with `SpeechSound.FromSymbol(symbol)`
or the explicit cast `(SpeechSound)symbol`. Both reject an uninitialized symbol with
`ArgumentOutOfRangeException`. A sound still converts implicitly to its sequence of symbols.
Converting a span of symbols to a sequence still makes a copy.

```csharp
using Indelvi.Speech;

var symbol = SpeechSymbol.VoicelessVelarPlosive;
var sound = SpeechSound.FromSymbol(symbol);
SpeechSymbolSequence symbols = sound;
```

Existing readable JSON and database values still read the same way. Check the following before writing new data.

- Use nullable types for missing symbols or sounds. The JSON writer now rejects an uninitialized symbol and
  `SpeechSound.Empty`. Empty sequences and transcriptions still round-trip.
- Use strict IPA symbols for storage. JSON now rejects other encodings, even inside a sound, sequence or
  transcription. For keyboard input, see [accepted characters](#accepted-characters).
- JSON and EF Core now reject a transcription without delimiters that starts or ends with a word break.
  The reader trims those spaces. If the spaces matter, use the appropriate notation with delimiters, such
  as `[ k ]` for a phonetic transcription. To discard surrounding spaces deliberately, parse the text before
  saving it. A space on its own remains a valid symbol and sound.

## Store with EF Core

`Indelvi.Speech.EntityFrameworkCore` has a converter for each kind of column.

| Converter | Column |
| --- | --- |
| `SpeechSoundToStringConverter` | The sound's text, such as `t͡ʃ` |
| `SpeechTranscriptionToStringConverter` | The transcription with its delimiters, such as `/ˈkɪtən/` |
| `SpeechTranscriptionListToJsonStringConverter` | A JSON array of transcriptions, such as `["/ˈkɪtən/","[ˈkʰɪtən]"]` |

```csharp
using System.Collections.Generic;
using Indelvi.Speech;
using Indelvi.Speech.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

internal sealed class Pronunciation
{
    public int Id { get; init; }
    public SpeechTranscription Preferred { get; set; }
    public IList<SpeechTranscription> Alternatives { get; init; } = [];
}

internal sealed class PronunciationContext(DbContextOptions<PronunciationContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var pronunciation = modelBuilder.Entity<Pronunciation>();
        pronunciation.Property(p => p.Preferred).HasConversion(SpeechTranscriptionToStringConverter.Default);
        pronunciation.Property(p => p.Alternatives).HasSpeechTranscriptionListConversion();
    }
}
```

`HasSpeechTranscriptionListConversion` sets both the converter and `SpeechTranscriptionListComparer.Default`.
The comparer copies the list and compares its elements in order so EF Core can save edits made inside the list.

The converters throw `InvalidOperationException` for invalid stored text and for values they could not read back
unchanged. A single transcription has no length limit. Each transcription in a list must fit the JSON limit of
16,384 symbols. If conversion fails during `SaveChanges`, EF Core throws a `DbUpdateException` that holds the
original exception and saves nothing. For a missing sound or transcription, use a nullable property and column.

EF Core also converts the values in a query, so a query that compares with `SpeechSound.Empty` throws too. A row can
still hold an empty sound, because an earlier version could save one and a migration that adds a required column puts
`''` in every row. Find and change such rows with SQL. This example is for SQLite:

```csharp
var replacement = "k"; // the sound that is right for these rows
context.Database.ExecuteSql($"UPDATE Words SET Initial = {replacement} WHERE Initial = ''");
```

Write `NULL` instead only where both the property and the column are nullable. On SQL Server, use
`WHERE DATALENGTH(Initial) = 0`. SQL Server
[ignores trailing spaces](https://learn.microsoft.com/sql/t-sql/language-elements/string-comparison-assignment#remarks)
when it compares strings, so `Initial = ''` also finds a space, which is the valid sound `SpeechSymbol.WordBreak`.

A [compiled model](https://learn.microsoft.com/ef/core/performance/advanced-performance-topics#compiled-models) needs
one more setting. EF Core converts each property's sentinel (the value it treats as unset) when it generates the model,
and the sentinel of a `SpeechSound` property is the empty sound. For a property that is not nullable and that the
application always writes, choose any other sound:

```csharp
word.Property(w => w.Initial).HasConversion(SpeechSoundToStringConverter.Default)
    .HasSentinel(SpeechSound.VoicelessBilabialPlosive);
```

Do this only when the database does not generate a default for the column. Otherwise EF Core could omit a real sound
that equals the sentinel.

The text holds characters outside ASCII, so the column must hold Unicode, as EF Core's string columns do by default.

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

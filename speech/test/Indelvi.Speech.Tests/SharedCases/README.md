# Shared speech sounds

Libraries in other languages copy these files, so that all of them have the same speech sounds. In this repository,
[`SharedCaseTests`](../SharedCaseTests.cs) checks both files against .NET.

| File | What it holds |
| --- | --- |
| [`speech-sounds.json`](speech-sounds.json) | The symbols that .NET accepts, the speech sounds that it names, and the English phonemes. |
| [`speech-sound-readings.json`](speech-sound-readings.json) | Text, and the speech sound that .NET reads from it. |

Many symbols look like another character, so the files escape every character outside ASCII. Compare text by its code
points. Some languages, Swift for one, count `ç` as equal to `c` followed by a cedilla, but these files don't.

## The list of speech sounds

| List | What it holds |
| --- | --- |
| `symbols` | Every character that a speech sound can have. `kind` is missing for the ejective mark, the tie bar and the word break. |
| `sounds` | The sounds that .NET names, then the eight diphthongs of British English, which have no `name`. |
| `phonemes` | The English phonemes. `allophones` are the sounds that also pronounce the phoneme, in the order of their code points. For `igh`, they include its `abstraction`. |

A name is the one in [`SpeechSymbol`](../../../src/Indelvi.Speech/SpeechSymbol.cs),
[`SpeechSound`](../../../src/Indelvi.Speech/SpeechSound.cs) or
[`Phonemes.English`](../../../src/Indelvi.Speech/Phonemes.cs). A symbol and a sound can have different names for the
same character: `a` is `OpenFrontUnrounded` as a symbol and `OpenFrontUnroundedVowel` as a sound.

A speech sound does not have to be in the list. It can be any one to eight of the symbols, such as `pʰ`.

## The readings

A case has either the `sound` that .NET reads or `rejected`, which is `true` if a reader must refuse the text.

.NET first looks for the text's characters in `symbols`. If one is missing, it splits each letter from its accents
(Unicode's form NFD), joins a `c` and its cedilla again, and looks once more. A sound keeps the order of its marks
unless its text had to be split.

`type` is missing if the sound is neither a consonant nor a vowel. .NET ignores stress marks at the start and takes the
type from the next symbol. The one exception is `j` followed by `u`, which is a vowel, as in ⟨view⟩.

## Copy or change the files

The symbols and their names are adapted from *The Unicode Cookbook for Linguists*, under CC BY 4.0. A library that
copies the list must include the [notice](../../../src/Indelvi.Speech/THIRD-PARTY-NOTICES.txt) too.

When you add a symbol, sound or phoneme to .NET, the test fails and prints the line to add. Applications store these
sounds, so if an existing line or case has to change, say so in the pull request. Every library that copied it must
change too.

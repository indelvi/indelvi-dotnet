# Shared cases

Libraries in other languages copy these files and test against them, so that all of them read, write and identify the
same data. In this repository, [`SharedCaseTests`](../SharedCaseTests.cs) checks every case against .NET.

| File | What it holds |
| --- | --- |
| [`observations.json`](observations.json) | Observations of all 22 measure types as compact JSON, and text that is not a valid observation. |
| [`measures.json`](measures.json) | Measures of all 22 types as JSON, and text that is not a valid measure. |
| [`identifiers.json`](identifiers.json) | The identifiers that words, sentences and checklist items get from their text. |

## Observations and measures

| Property | Meaning |
| --- | --- |
| `name` | What the case is about. No two cases in a list have the same name. |
| `json` | The text to read. |
| `rejected` | `true` if a reader must refuse the text. |
| `reads` | What the text means, if a reader must accept it. |
| `writes` | The JSON that .NET then writes, if it differs from `json`. |

In `reads`:

- `type` is a name from [`MeasureType`](../../../../observations/src/Indelvi.Observations.Abstractions/MeasureType.cs).
- `recorded` is missing if the observation has no recording time, and `parameter` is missing if its type has none.
- `value` is `true` or `false` for a binary answer, a name for a rating, and a number for a count or an amount.
- A measure has all its properties, with the default of each one that `json` leaves out.

Another library can write different text with the same meaning. For example, it can escape other characters, or write
`1.5` for the amount `1.50`. The type must still come first.

Compare text by its code points. Some languages, Swift for one, count `ç` as equal to `c` followed by a cedilla, but
these files don't.

The files have no whole numbers written as `1.0` or `1e3`. .NET refuses them, but many JSON readers can't tell them
from `1`.

## Identifiers

Each case has the text and either its `id` or `rejected`, which is `true` if the text is empty or only white space. .NET
joins these bytes with nothing between them:

| List | Bytes |
| --- | --- |
| `wordMeanings` | The label, the part of speech, and the treebank tag if there is one. |
| `words` | The meaning as 8 bytes with the lowest first, the word, and the language. |
| `sentenceMeanings` | The definition. |
| `sentences` | The meaning as decimal digits, the language, and the sentence. |
| `checklistItems` | The reference. |

Text is UTF-8, exactly as given. A language has its standard letter case, such as `zh-Hant-TW`. .NET hashes the bytes
with the 64-bit form of XXH3 and scales the hash to the range from 100000000001 to 999999999999.
[`IdentifierValue`](../../../../observations/src/Shared/IdentifierValue.cs) has the calculation. It rounds to the 28
digits of a .NET `decimal`, so exact or floating-point arithmetic can give another identifier.

## Change a case

Applications store this JSON and these identifiers. Add a case when you add a measure type or change what a reader
accepts. If an existing case has to change, say so in the pull request, because every library that copied it must change
too.

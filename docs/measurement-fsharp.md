# F# units for measurements and observations

See the [Indelvi API](observations.md) and [implementation plan](measurement-plan.md).

**Use F# units for calculations and explicit runtime units for interchange.** A caller should be
able to work with `decimal<s>`, submit a duration to a definition stored in minutes, and get the
same stored value as a C# caller. A reader with only a catalogue and JSON must also be able to
interpret that number.

The [F# language reference](https://learn.microsoft.com/en-us/dotnet/fsharp/language-reference/units-of-measure)
describes both the arithmetic checks and the erasure of units at runtime. A measured number carries
no recoverable UCUM code in a CLR type, a JSON number or a Numerics data-type tag. The compiler
also cannot decide whether two observations describe different children or overlapping periods.

## A working example today

The following example runs with F# 11, Observations 0.1.0, Values 0.2.0 and Numerics 0.7.0
referenced. The fixed definition makes the unit known to the recording function. The local
conversion illustrates unit checking. Replace it with the common converter when handling input
that can require rounding.

```fsharp
open System
open Microsoft.FSharp.Data.UnitSystems.SI.UnitSymbols
open Axiotypic.Values.Units
open Axiotypic.Numerics
open Indelvi.Observations

[<Measure>] type minute

let minutesFromSeconds (x: decimal<s>) = x / 60M<s/minute>

let practice =
    Measure<Amount>(
        Uri("https://example.org/practice"),
        MeasurementLevel.Ratio, "Duration", "Time spent practising",
        unit = "min", isExtensive = true)

let recordMinutes (x: decimal<minute>) =
    practice.CreateObservation(Amount(decimal x))

let recorded = minutesFromSeconds 90M<s> |> recordMinutes
if recorded.Value.GetAmount() <> 1.5M then failwith "duration"

let toMetres (value: Length) : float<m> =
    LanguagePrimitives.FloatWithMeasure value.Metres

let length = Length.FromMillimetres(1500.) |> toMetres
if length <> 1.5<m> then failwith "length"

let times = Series.Create([| 60.<s>; 90.<s> |], name = "elapsed")
let first: float<s> = times[0]
if times.ItemType <> typeof<float> then failwith "element type"

let meanMeasured<[<Measure>] 'u> (xs: decimal<'u> array) : decimal<'u> =
    let raw = Array.map decimal xs
    let result = SpanPrimitives.Mean<decimal>(ReadOnlySpan<decimal>(raw))
    LanguagePrimitives.DecimalWithMeasure result

let average: decimal<s> = meanMeasured [| 60M<s>; 90M<s> |]
if average <> 75M<s> then failwith "mean"
```

Two useful compile checks are deliberately omitted from the running example.

| Expression | Result with those versions | Design consequence |
| --- | --- | --- |
| `recordMinutes 90M<s>` | FS0001, the units differ | A function accepting a known unit catches an accidental substitution. |
| `times.Mean()` | FS0041, no matching generic numeric overload | Measured indexing works, but the C# numeric constraints do not resolve here. Use the proposed Numerics companion for measured reductions. |

The measured array in `meanMeasured` is copied to keep the conversion obvious. A production
wrapper should benchmark that copy. Optimise only after verifying that slicing, lifetime and
aliasing remain correct. A mean of durations is meaningful if the cases justify it. The generic
function has no information about a measure's protocol.

## Proposed Indelvi binding

Run this separately from the earlier example. It uses the proposed Axiotypic and Indelvi
types. The two libraries both define `Observation`. Keep the Indelvi namespace open and qualify
the shared type when writing a signature.

```fsharp
open System
open Axiotypic.Measurements
open Axiotypic.Values.Units
open Indelvi.Observations
open Microsoft.FSharp.Data.UnitSystems.SI.UnitSymbols

let practice =
    Measure<Amount>(
        Uri("https://example.org/measures/practice-v1"),
        MeasurementLevel.Ratio, "Practice", "Time spent practising independently.",
        unit = "min", isExtensive = true)

let binding =
    MeasureBinding.Duration(
        practice, DefinitionId("practice.duration", 1),
        procedureKey = "independent-practice-v1", maximum = 240M)

let catalogue = MeasureCatalogue.Create(ObservationShapeRegistry.Default, binding)
let duration = catalogue.Resolve<Amount, decimal>(practice.Id)

let recordSeconds (x: decimal<s>) =
    let input = DecimalQuantity(decimal x, KnownUnits.Second)
    AssessmentRecording.RecordQuantity(duration, input, TimeProvider.System)

let local = recordSeconds 90M<s>
let shared = ObservationExchange.Export(duration, local, "child-7", "timer-1")
let restored = ObservationExchange.Import(duration, shared)

if shared.Value <> 1.5M || not (local.Equals(restored.Local)) then
    failwith "duration round trip"
```

The static type of `recordSeconds` protects a caller from passing minutes. The conversion to
`decimal` inside the function discards that annotation. Keep it next to the known source unit.
`AssessmentRecording` resolves the target through the registered measure and delegates the
conversion to Values. `ObservationExchange` exports the existing stored number. It never
applies the factor of 60 again.

## With the optional Values companion

Once `Axiotypic.Values.FSharp` is available, use its opaque bindings. Reuse the definition,
catalogue and handle above and replace the local `recordSeconds` helper with this proposed call.

```fsharp
open Axiotypic.Values.FSharp

let recordTimer (seconds: decimal<s>) =
    let input = UnitBindings.ofDecimal UnitBindings.seconds seconds
    AssessmentRecording.RecordQuantity(duration, input, TimeProvider.System)

let sample = recordTimer 90M<s>
let source = DecimalQuantity(90M, KnownUnits.Second)
let displayed: decimal<minute> = UnitBindings.inExact UnitBindings.minutes source

if sample.Value.GetAmount() <> decimal displayed then failwith "binding"
```

The local result wraps an `Amount`. Its `GetAmount()` returns the stored decimal. The shared
result in the previous example already exposes the decimal directly.

The public `minute` type comes from the companion. Do not redeclare it in the application.
`UnitBindings.ofDecimal UnitBindings.minutes 90M<s>` must fail at compile time. A unit read
from a file needs runtime validation. Resolve it by quantity kind and code before creating
a `DecimalQuantity`. Use `UnitBindings.tryInExact` to distinguish an inexact conversion from
an incompatible quantity. A value of one second in minutes needs an explicit rounding choice.
Retain the source quantity and rounding policy for any approximation.

## Where the F# code belongs

- Values.FSharp owns measured bindings. Numerics.FSharp owns measured reductions, including
  the units of means, squared units of variance and dimensionless correlation.
- Indelvi supplies the same typed handles, factories and diagnostics in both languages. Start
  with ordinary .NET methods and a compiled F# consumer. A separate Indelvi F# package would
  need a distinct benefit beyond composing those calls.
- Cohort selection and the definition of a trial remain in Indelvi. Use shared column metadata
  and a common validity mask. Compile-time units cannot prevent double counting overlapping
  practice sessions or averaging nominal response codes.

## Release checks

1. Keep the current example compiling against the baseline. Compile the proposed example against
   packed candidates when the dependencies are available. Verify that C# recording clients do
   not acquire a dependency on FSharp.Core or Numerics.
2. Write in F# and read in C#, then reverse the direction. Compare local IDs, typed target,
   case, value, unit, definition revision, observed instant and optional recording time. Keep
   a missing shared result separate from an Indelvi rating whose valid code is zero.
3. Test measured seconds, runtime kilograms supplied as a duration, the 240-minute bound,
   an inexact conversion and a mismatched target scheme. Compile invalid unit expressions
   separately and verify the diagnostic reason so a missing assembly cannot satisfy the test.
4. Pass an ordinal rating through the same projection in both languages. Require the same
   category keys, excluded rows and lower median. A successful numeric conversion cannot
   authorise arithmetic on a rating.

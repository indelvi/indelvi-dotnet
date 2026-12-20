# Observations

A measure defines what to record. An observation pairs the measure's identifier with a value and
the time it was observed. The time it was recorded can be later.

All packages target .NET 11. The model and its abstractions use the `Indelvi.Observations` namespace.

| Package | When to use it |
| --- | --- |
| `Indelvi.Observations.Abstractions` | Define a value or parameter, or work with the `IMeasure` and `IObservation` interfaces. |
| `Indelvi.Observations` | Create measures, record observations and read or write them as JSON. This package includes a dependency on the abstractions. |
| `Indelvi.Observations.EntityFrameworkCore` | Map identifiers, counts and amounts to database columns. Depends on the abstractions and EF Core. |

## Record a count

This measure counts completed laps. Its URI identifies the measure across observations.
An absolute count uses whole numbers and needs no separate unit.

```csharp
using System;
using System.Text.Json;
using Indelvi.Observations;

var laps = new Measure<Count>(
    new Uri("https://example.org/measures/completed-laps"),
    MeasurementLevel.Absolute,
    "Completed laps",
    "The participant completed this many laps.");

Observation observation = Observation.Create(laps, new Count(3u));
var json = JsonSerializer.Serialize(observation);
var restored = JsonSerializer.Deserialize<Observation>(json);

if (restored is Observation<Count> count)
{
    Console.WriteLine(count.Value);
}
```

Serialising through the base type includes the numeric discriminator. Its JSON property is
`d` for an observation and `type` for a measure. Observations store times in UTC and write
them as Unix milliseconds. Both `Observation` and `IObservation` include the recording time
(`r`) for historical observations.

An observation needs a valid measure identifier and a time on or after 1 January 2000 UTC.
Use a named rating for `Completeness` and `SpeechClarity`. Their default value is invalid.
If you define a value type whose default cannot be recorded, implement
`IObservationValue.IsDefaultValid` to return `false`.

## Add a parameter

`ObservationShapeRegistry.Default` provides six value types without parameters. These are
`Binary`, `BehaviorFrequency`, `Count`, `Amount`, `SpeechClarity` and `Completeness`.

To distinguish individual items within a measure, implement `IObservationParameter` and use
`ObservationShape.Create<TValue, TParam>` with a distinct measure type. Add the shape with
`WithShapes` and apply the resulting registry's `ModifyJsonTypeInfo` to the JSON resolver.
If you generate JSON metadata at build time, include both derived types in the context and
serialise through the options that use the modified resolver.

`ObservationComparer.Measurement` orders parameters of the same type by their integer or
ordinal text identifiers. If distinct parameters can share an identifier, supply your own
comparer for sorted collections.

## Store values with Entity Framework Core

Install `Indelvi.Observations.EntityFrameworkCore` only in projects that use EF Core.
Add `using Indelvi.Observations.EntityFrameworkCore;` and configure each property in
`OnModelCreating`. For example, for a `Reading` entity with four typed properties:

```csharp
var reading = modelBuilder.Entity<Reading>();
reading.Property(r => r.Id).HasConversion(ObservationIdToInt64Converter.Default);
reading.Property(r => r.Measure).HasConversion(MeasureIdToInt64Converter.Default);
reading.Property(r => r.Samples).HasConversion(CountToInt64Converter.Default);
reading.Property(r => r.Distance).HasConversion(AmountToDecimalConverter.Default);
```

The first three converters store signed 64-bit integers. The amount converter passes the
`decimal` value to the database provider without rounding it. Choose a column that can
store both the whole and fractional digits your measurements need.

A `decimal(28, 16)` column allows 12 whole digits and 16 fractional digits. A valid
`Amount` such as `0.00000000000000001` needs 17 fractional digits and can round to zero
in that column. For finer measurements, choose a higher scale and enough precision for
the whole digits, or use another storage format that preserves the value.

The default converters throw `InvalidOperationException` when a stored value falls outside
the model type's range. Counts and amounts can be zero. Both identifiers must be nonzero.

### Compiled models

EF Core 11 writes the default identifier as zero when it generates a compiled model.
It converts that zero back to the default identifier when it loads the model.
For compiled models, use `ObservationIdToInt64Converter.WithZeroSentinel` and
`MeasureIdToInt64Converter.WithZeroSentinel` in place of the two `Default` instances above.
These converters also read zero from a row as an uninitialised identifier, so use them
only when the database enforces the valid identifier ranges. All other values pass
through the same validation as the default converters.

## Build and test

After configuring access to Axiotypic's value packages, run these commands from the repository root.

```shell
dotnet build observations/observations.slnf
dotnet test --solution observations/observations.slnf --no-build
```

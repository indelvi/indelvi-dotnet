// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

module Indelvi.Observations.FSharp.Tests.ValueTests

open Axiotypic.Values.Units
open Indelvi.Observations
open Xunit

// F# rejects this call if another public constructor has the same parameter names.
[<Fact>]
let ``a ground point accepts named arguments`` () =
    let point = GroundPoint(latitude = 51.5, longitude = -0.25, accuracy = Length.Zero)
    Assert.Equal(51.5, point.Latitude)
    Assert.Equal(-0.25, point.Longitude)

[<Fact>]
let ``count parses character and UTF-8 spans without a provider`` () =
    let expected = Count.Parse("12")
    Assert.Equal(expected, Count.Parse(System.ReadOnlySpan<char>([| '1'; '2' |])))
    Assert.Equal(expected, Count.Parse(System.ReadOnlySpan<byte>("12"B)))

[<Fact>]
let ``explicit conversions preserve the units and checked count arithmetic`` () =
    let ratio = SignedRatio(0.5M)
    let percent = ratio.ToPercent()
    Assert.Equal(50M, decimal percent)
    Assert.Equal(0.5M, decimal (percent.ToSignedRatio()))
    let count = Count(3u) - Count(1u)
    Assert.Equal(2UL, uint64 count)
    Assert.Equal(2L, int64 count)
    Assert.True(YesNo.Yes.ToBoolean())

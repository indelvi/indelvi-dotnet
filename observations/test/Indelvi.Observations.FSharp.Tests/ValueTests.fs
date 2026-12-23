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

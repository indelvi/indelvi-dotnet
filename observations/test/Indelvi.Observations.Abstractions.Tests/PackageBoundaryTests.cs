// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;

namespace Indelvi.Observations;

public sealed class PackageBoundaryTests
{
    // Package validation compares public members only, so it cannot see a change that breaks a shared internal one.
    [Fact]
    public void NoOtherPackageCanUseInternalMembers()
    {
        Assert.Empty(typeof(Amount).Assembly.GetCustomAttributes(typeof(InternalsVisibleToAttribute), inherit: false));
    }

    [Fact]
    public void TheMethodThatPublishedRecordingPackagesCall_IsPublic()
    {
        var time = new DateTimeOffset(2026, 1, 2, 3, 4, 5, 678, TimeSpan.FromHours(1));

        Assert.Equal(time, ObservationsDateTimeOffsetExtensions.TruncateToMillisecond(time.AddTicks(9999)));
    }

    [Fact]
    public void TheObservationIdMethodThatPublishedRecordingPackagesCall_IsPublic()
    {
#pragma warning disable CS0618 // The test is what keeps the obsolete method for those packages.
        Assert.Equal(667420532491, ObservationId.ToInt64(ObservationId.FromInt64(667420532491)));
#pragma warning restore CS0618
    }
}

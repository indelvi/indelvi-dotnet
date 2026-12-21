// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

public class YesNoExtensionsTests
{
    [Fact]
    public void Predicates_ReturnExpected()
    {
        Assert.True(YesNo.Yes.IsYes());
        Assert.False(YesNo.Yes.IsNo());
        Assert.True(YesNo.No.IsNo());
        Assert.False(YesNo.No.IsYes());
    }
}

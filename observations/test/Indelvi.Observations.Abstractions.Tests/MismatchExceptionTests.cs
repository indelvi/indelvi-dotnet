// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

public class MismatchExceptionTests
{
    [Fact]
    public void ParameterTypeMismatch_DefaultConstructor()
    {
        var ex = new ParameterTypeMismatchException();
        Assert.NotNull(ex.Message);
    }

    [Fact]
    public void ParameterTypeMismatch_MessageOnly()
    {
        var ex = new ParameterTypeMismatchException("oops");
        Assert.Equal("oops", ex.Message);
    }

    [Fact]
    public void ParameterTypeMismatch_MessageAndInner()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new ParameterTypeMismatchException("oops", inner);
        Assert.Equal("oops", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void ValueTypeMismatch_DefaultConstructor()
    {
        var ex = new ValueTypeMismatchException();
        Assert.NotNull(ex.Message);
    }

    [Fact]
    public void ValueTypeMismatch_MessageOnly()
    {
        var ex = new ValueTypeMismatchException("oops");
        Assert.Equal("oops", ex.Message);
    }

    [Fact]
    public void ValueTypeMismatch_MessageAndInner()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new ValueTypeMismatchException("oops", inner);
        Assert.Equal("oops", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }
}

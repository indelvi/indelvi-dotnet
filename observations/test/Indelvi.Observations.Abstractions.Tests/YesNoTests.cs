// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public class YesNoTests
{
    [Theory]
    [MemberData(nameof(Values))]
    public void SerializeDeserialize(YesNo value)
    {
        var json = JsonSerializer.Serialize(value);
        var deserialized = JsonSerializer.Deserialize<YesNo>(json);
        Assert.Equal(value, deserialized);
    }

    [Fact]
    public void ToBoolean()
    {
        Assert.True(YesNo.Yes.ToBoolean());
        Assert.False(YesNo.No.ToBoolean());
    }

    [Fact]
    public void Default_HasNoBooleanEquivalent()
    {
        YesNo value = default;

        _ = Assert.Throws<InvalidOperationException>(() => value.ToBoolean());
        _ = Assert.Throws<InvalidOperationException>(() => value.GetBinary());
        _ = Assert.Throws<InvalidOperationException>(() => (bool)value);
        _ = Assert.Throws<InvalidOperationException>(() => value.ConvertToDecimal());
        Assert.False(value.IsNo());
        Assert.False(value.IsYes());
    }

    [Fact]
    public void FromBoolean()
    {
        Assert.Equal(YesNo.Yes, YesNo.FromBoolean(true));
        Assert.Equal(YesNo.No, YesNo.FromBoolean(false));
    }

    public static TheoryData<YesNo> Values { get; } = [YesNo.No, YesNo.Yes,];
}

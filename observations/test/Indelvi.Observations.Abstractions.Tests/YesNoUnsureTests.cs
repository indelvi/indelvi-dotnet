// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;

namespace Indelvi.Observations;

public class YesNoUnsureTests
{
    [Theory]
    [MemberData(nameof(Values))]
    public void SerializeDeserialize(YesNoUnsure value)
    {
        var json = JsonSerializer.Serialize(value);
        var deserialized = JsonSerializer.Deserialize<YesNoUnsure>(json);
        Assert.Equal(value, deserialized);
    }

    public static TheoryData<YesNoUnsure> Values { get; } = [YesNoUnsure.No, YesNoUnsure.Yes, YesNoUnsure.Unsure,];
}

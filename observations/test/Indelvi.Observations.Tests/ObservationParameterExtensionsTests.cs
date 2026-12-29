// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

public class ObservationParameterExtensionsTests
{
    [Fact]
    public void An_integer_parameter_exposes_its_id_and_rejects_a_text_lookup()
    {
        var parameter = new TestParameter(42);

        Assert.Equal(MeasurementParameterType.Integer, parameter.GetParameterType());
        Assert.Equal(parameter.Value, parameter.GetIntegerId());
        _ = Assert.Throws<ParameterTypeMismatchException>(() => { _ = parameter.GetTextId().Length; });
    }
}

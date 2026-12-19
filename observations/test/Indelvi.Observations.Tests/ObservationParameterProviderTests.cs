// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

public class ObservationParameterProviderTests
{
    [Fact]
    public void A_type_that_is_not_a_parameter_throws_the_same_exception_from_each_method()
    {
        var provider = ObservationParameterProvider<Guid>.Default;

        Assert.Contains(
            nameof(IObservationParameter),
            Assert.Throws<InvalidOperationException>(() => provider.GetParameterType(Guid.Empty)).Message,
            StringComparison.Ordinal);
        _ = Assert.Throws<InvalidOperationException>(() => provider.GetIntegerId(Guid.Empty));
        _ = Assert.Throws<InvalidOperationException>(() => { _ = provider.GetTextId(Guid.Empty).Length; });
    }

    [Fact]
    public void An_integer_parameter_exposes_its_id_and_rejects_a_text_lookup()
    {
        var parameter = new TestParameter(42);
        var provider = ObservationParameterProvider<TestParameter>.Default;

        Assert.Equal(MeasurementParameterType.Integer, provider.GetParameterType(parameter));
        Assert.Equal(parameter.Value, provider.GetIntegerId(parameter));
        _ = Assert.Throws<ParameterTypeMismatchException>(() => { _ = provider.GetTextId(parameter).Length; });
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Reflection;

namespace Indelvi.Observations;

public class AssessmentIssueCodesTests
{
    [Fact]
    public void Codes_KeepTheirPublishedValues()
    {
        // Applications store these values as keys of IssueCounts, so a release must not change them.
        string[] published =
        [
            "AmbiguousBinding",
            "ConversionFailed",
            "DefinitionConflict",
            "InvalidRecordKey",
            "InvalidTarget",
            "MeasureMismatch",
            "MissingResult",
            "ProcedureMismatch",
            "RecordConflict",
            "ScopeMismatch",
            "ShapeMismatch",
            "UnknownMeasure",
            "UnknownScope",
            "UnrepresentableTime",
            "UnresolvedMeasure",
        ];

        var codes = typeof(AssessmentIssueCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .ToDictionary(f => f.Name, f => (string)f.GetRawConstantValue()!, StringComparer.Ordinal);

        Assert.Equal(published, codes.Keys.Order(StringComparer.Ordinal));
        Assert.All(codes, code => Assert.Equal(code.Key, code.Value));
    }
}

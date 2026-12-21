// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;
using Axiotypic.Values.Units;

namespace Indelvi.Observations;

/// <summary>Describes a rejected assessment operation without including a case or record key.</summary>
public sealed record AssessmentIssue(string Code, string Path, string Message)
{
    /// <summary>The precise units error, if conversion failed.</summary>
    public ConversionError? ConversionError { get; init; }

    /// <summary>The original definition validation issue, if available.</summary>
    public ValidationIssue? Validation { get; init; }

    internal static AssessmentIssue FromValidation(ValidationIssue issue)
    {
        return new(issue.Code, issue.Path, issue.Message) { Validation = issue, ConversionError = issue.ConversionError };
    }

    internal static IReadOnlyDictionary<string, int> CountByCode(IEnumerable<AssessmentIssue?> issues)
    {
        return issues.OfType<AssessmentIssue>().CountBy(issue => issue.Code, StringComparer.Ordinal)
            .ToDictionary(StringComparer.Ordinal).AsReadOnly();
    }

    internal ArgumentException ToException()
    {
        return new(Message, Path);
    }
}

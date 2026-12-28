// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>
/// The exception that a method throws for an <see cref="AssessmentIssue"/>. A <c>Try</c> counterpart, where
/// there is one, reports the same issue.
/// </summary>
/// <remarks>
/// <para>
/// Route on <see cref="Issue"/>, as with the <c>Try</c> method, rather than on the message. The issue keeps
/// its <see cref="AssessmentIssue.ConversionError"/> and <see cref="AssessmentIssue.Validation"/>.
/// </para>
/// <para>
/// The exception derives from <see cref="ArgumentException"/>, because the rejected value is always an
/// argument of the method that threw. <see cref="ArgumentException.ParamName"/> is <see langword="null"/>:
/// <see cref="AssessmentIssue.Path"/> locates the fault within the data, which a parameter name cannot.
/// Call the <c>Try</c> method instead for data from a source that you do not control.
/// </para>
/// </remarks>
public sealed class AssessmentIssueException : ArgumentException
{
    /// <summary>Initializes a new exception for an issue, with the issue's message.</summary>
    /// <param name="issue">The issue that the operation reported.</param>
    /// <exception cref="ArgumentNullException"><paramref name="issue"/> is <see langword="null"/>.</exception>
    public AssessmentIssueException(AssessmentIssue issue)
        : base(GetMessage(issue))
    {
        Issue = issue;
    }

    internal AssessmentIssueException(AssessmentIssue issue, int rowIndex)
        : this(issue)
    {
        RowIndex = rowIndex;
    }

    /// <summary>The issue that the operation reported.</summary>
    public AssessmentIssue Issue { get; }

    /// <summary>The zero-based row that failed during batch export, or <see langword="null"/> otherwise.</summary>
    public int? RowIndex { get; }

    private static string GetMessage(AssessmentIssue issue)
    {
        ArgumentNullException.ThrowIfNull(issue);
        return issue.Message;
    }
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

namespace Indelvi.Observations;

/// <summary>The codes that Indelvi gives an <see cref="AssessmentIssue"/>.</summary>
/// <remarks>
/// <para>
/// Route on <see cref="AssessmentIssue.Code"/> with these constants and an ordinal comparison. The values
/// do not change between releases, because reports such as <see cref="BatchImport{TLocal, TStored}.IssueCounts"/>
/// use them as keys.
/// </para>
/// <para>
/// A code can also come from Axiotypic's validation of an answer against its shared definition. Such an
/// issue carries the original in <see cref="AssessmentIssue.Validation"/>, and its code is not listed here.
/// </para>
/// </remarks>
public static class AssessmentIssueCodes
{
    /// <summary>More than one local binding matches a row of a dataset.</summary>
    public const string AmbiguousBinding = nameof(AmbiguousBinding);

    /// <summary>
    /// A quantity cannot be converted exactly to the storage unit. <see cref="AssessmentIssue.ConversionError"/> says why.
    /// </summary>
    public const string ConversionFailed = nameof(ConversionFailed);

    /// <summary>
    /// A local or shared definition differs from the binding, its revision differs, or a historical definition has
    /// conflicting interpretations.
    /// </summary>
    public const string DefinitionConflict = nameof(DefinitionConflict);

    /// <summary>The record key is not a canonical observation identifier.</summary>
    public const string InvalidRecordKey = nameof(InvalidRecordKey);

    /// <summary>
    /// The target is absent, unexpected or cannot be represented, or its scheme does not match the procedure.
    /// </summary>
    public const string InvalidTarget = nameof(InvalidTarget);

    /// <summary>The answer belongs to another measure.</summary>
    public const string MeasureMismatch = nameof(MeasureMismatch);

    /// <summary>The shared answer is a missing response, which has no compact observation.</summary>
    public const string MissingResult = nameof(MissingResult);

    /// <summary>The procedure differs from the registered protocol.</summary>
    public const string ProcedureMismatch = nameof(ProcedureMismatch);

    /// <summary>
    /// One source and record key identify different answers. Every copy with a verified scope receives this code.
    /// </summary>
    public const string RecordConflict = nameof(RecordConflict);

    /// <summary>The case or source differs from the expected scope.</summary>
    public const string ScopeMismatch = nameof(ScopeMismatch);

    /// <summary>The requested types or the compact shape differ from the binding.</summary>
    public const string ShapeMismatch = nameof(ShapeMismatch);

    /// <summary>The catalog has no binding for the measure.</summary>
    public const string UnknownMeasure = nameof(UnknownMeasure);

    /// <summary>No trusted case and source mapping is available for the row.</summary>
    public const string UnknownScope = nameof(UnknownScope);

    /// <summary>
    /// A time is outside the recording window or cannot be represented in a compact observation, such as an
    /// interval or an instant with sub-millisecond precision.
    /// </summary>
    public const string UnrepresentableTime = nameof(UnrepresentableTime);

    /// <summary>A historical definition or its duration unit is unresolved.</summary>
    public const string UnresolvedMeasure = nameof(UnresolvedMeasure);
}

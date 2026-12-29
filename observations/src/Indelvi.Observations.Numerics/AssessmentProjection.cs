// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements.Numerics;
using Axiotypic.Observations;

namespace Indelvi.Observations.Numerics;

/// <summary>A source decision. A preserved missing row has an output index and a missing reason.</summary>
/// <param name="SourceIndex">The zero-based index in the original batch.</param>
/// <param name="Context">The observation context of the source row.</param>
/// <param name="MissingReason">The reason the source result is missing, or null if the row has a value.</param>
/// <param name="OutputIndex">The zero-based index in the projected column, or null if the row was excluded.</param>
/// <param name="Exclusion">Why the projection excluded the row, or null if it retained the row.</param>
public sealed record AssessmentRow(int SourceIndex, ObservationContext Context, MissingReason? MissingReason,
    int? OutputIndex, AssessmentExclusion? Exclusion);

/// <summary>The outcome for every original row, including rows outside the selection.</summary>
public sealed class AssessmentReport
{
    internal AssessmentReport(AssessmentRow[] rows)
    {
        Rows = Array.AsReadOnly(rows);
    }

    /// <summary>Outcomes in original order.</summary>
    public IReadOnlyList<AssessmentRow> Rows { get; }
}

/// <summary>A measured column accompanied by the selected population and source positions.</summary>
public sealed class AssessmentProjection<T> where T : notnull, IEquatable<T>
{
    internal AssessmentProjection(AssessmentCohort<T> cohort, ColumnProjection<T> column, AssessmentReport report)
    {
        Cohort = cohort;
        Column = column;
        Report = report;
    }

    /// <summary>The complete source and the eligibility decisions.</summary>
    public AssessmentCohort<T> Cohort { get; }

    /// <summary>The typed Numerics values, validity and original row map.</summary>
    public ColumnProjection<T> Column { get; }

    /// <summary>The outcome for every source position.</summary>
    public AssessmentReport Report { get; }
}

/// <summary>A requested floating-point projection with the original decimal values and unit.</summary>
public sealed class ApproximateProjection
{
    internal ApproximateProjection(AssessmentProjection<decimal> exact, ColumnProjection<double> column)
    {
        Exact = exact;
        Column = column;
    }

    /// <summary>The exact results, original definition and cohort.</summary>
    public AssessmentProjection<decimal> Exact { get; }

    /// <summary>The approximate column. Distinct decimal observations can coincide here.</summary>
    public ColumnProjection<double> Column { get; }

    /// <summary>The row map shared by the two representations.</summary>
    public AssessmentReport Report => Exact.Report;
}

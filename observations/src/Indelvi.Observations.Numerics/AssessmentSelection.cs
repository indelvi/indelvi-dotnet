// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Collections.Frozen;
using Axiotypic.Observations;

namespace Indelvi.Observations.Numerics;

/// <summary>The expected population, procedure, optional single target and eligibility rule.</summary>
public sealed class AssessmentSelection
{
    /// <summary>Snapshots the expected cases. An empty set selects no cases.</summary>
    /// <remarks>The predicate sees matching contexts before missingness is considered.</remarks>
    public AssessmentSelection(string procedureKey, IEnumerable<string> caseKeys,
        Func<ObservationContext, bool> isEligible, string? targetKey = null, string? populationKey = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(procedureKey);
        ArgumentNullException.ThrowIfNull(caseKeys);
        ArgumentNullException.ThrowIfNull(isEligible);
        if (targetKey is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(targetKey);
        }

        if (populationKey is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(populationKey);
        }

        var cases = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in caseKeys)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("A case key is null, empty or white space.", nameof(caseKeys));
            }

            _ = cases.Add(key);
        }

        CaseKeys = cases.ToFrozenSet(StringComparer.Ordinal);
        ProcedureKey = procedureKey;
        TargetKey = targetKey;
        PopulationKey = populationKey;
        IsEligible = isEligible;
    }

    /// <summary>Cases in scope, including any without observations.</summary>
    public IReadOnlySet<string> CaseKeys { get; }

    /// <summary>The registered procedure required for this analysis.</summary>
    public string ProcedureKey { get; }

    /// <summary>The canonical target key, or null for an untargeted measure.</summary>
    public string? TargetKey { get; }

    /// <summary>The population grouping, required if the variable declares one.</summary>
    public string? PopulationKey { get; }

    internal Func<ObservationContext, bool> IsEligible { get; }
}

/// <summary>Why an assessment row did not contribute to the output.</summary>
public enum AssessmentExclusion
{
    /// <summary>The case is outside the selected population.</summary>
    OtherCase,
    /// <summary>The row was collected under a different procedure.</summary>
    OtherProcedure,
    /// <summary>The row concerns another target.</summary>
    OtherTarget,
    /// <summary>The eligibility predicate declined this context.</summary>
    Ineligible,
    /// <summary>An identical result already appeared with this source and record key.</summary>
    Retransmission,
    /// <summary>A selected missing result was omitted by the projection policy.</summary>
    Missing,
}

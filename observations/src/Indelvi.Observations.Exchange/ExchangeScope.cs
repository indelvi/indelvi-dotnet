// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>The case and source namespace supplied independently by the receiving application.</summary>
public sealed record ExchangeScope
{
    /// <summary>Sets the required case and source keys.</summary>
    /// <exception cref="ArgumentException">A key is blank or contains an unpaired UTF-16 surrogate, which JSON
    /// cannot hold.</exception>
    public ExchangeScope(string caseKey, string sourceKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(caseKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceKey);
        ExchangeText.ThrowIfUnpairedSurrogate(caseKey, nameof(caseKey));
        ExchangeText.ThrowIfUnpairedSurrogate(sourceKey, nameof(sourceKey));
        CaseKey = caseKey;
        SourceKey = sourceKey;
    }

    /// <summary>The case being assessed.</summary>
    public string CaseKey { get; }

    /// <summary>The namespace for the original record key.</summary>
    public string SourceKey { get; }

    internal bool Matches(Shared.ObservationContext context)
    {
        return context.SourceKey == SourceKey && context.CaseKey == CaseKey;
    }
}

/// <summary>A restored compact observation paired with its full, original shared context.</summary>
public sealed class ImportedObservation<TLocal, TStored> where TLocal : Observation where TStored : notnull
{
    internal ImportedObservation(TLocal local, Shared.Observation<TStored> source, object registration)
    {
        Local = local;
        Source = source;
        Registration = registration;
    }

    /// <summary>The local answer with the original identifier and UTC timestamps.</summary>
    public TLocal Local { get; }

    /// <summary>The unmodified result, including source offsets, case and result availability.</summary>
    public Shared.Observation<TStored> Source { get; }

    internal object Registration { get; }
}

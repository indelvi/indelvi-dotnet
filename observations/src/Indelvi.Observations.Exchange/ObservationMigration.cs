// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Values.Units;

namespace Indelvi.Observations;

/// <summary>Whether a historical measure can be interpreted under the selected mapping.</summary>
public enum MigrationStatus
{
    /// <summary>Required evidence, such as a known unit or a registered measure, is absent.</summary>
    Unresolved,
    /// <summary>The original identity, shape and representation are usable unchanged.</summary>
    Compatible,
    /// <summary>An explicitly mapped duration can be converted, subject to exact per-value checks.</summary>
    Convertible,
    /// <summary>Definitions disagree or more than one interpretation is possible.</summary>
    Conflicting,
}

/// <summary>The disposition of one historical identifier in a source catalog revision.</summary>
public sealed class MigrationEntry
{
    internal MigrationEntry(Measure original, IExchangeRegistration? destination, MigrationStatus status,
        UnitDefinition? sourceUnit = null)
    {
        Original = original;
        Registration = destination;
        Status = status;
        SourceUnit = sourceUnit;
    }

    /// <summary>The first declaration encountered for the identifier. Conflicting declarations block all its rows.</summary>
    public Measure Original { get; }

    /// <summary>The selected local destination, if known.</summary>
    public Measure? Destination => Registration?.Measure;

    /// <summary>Whether the representation can be used or requires further evidence.</summary>
    public MigrationStatus Status { get; }

    internal IExchangeRegistration? Registration { get; }
    internal UnitDefinition? SourceUnit { get; }
}

/// <summary>Inventories one source catalog revision before reading compact records.</summary>
public static class ObservationMigration
{
    /// <summary>Compares archived definitions with trusted registrations, without changing the originals.</summary>
    /// <remarks>Use a separate plan for each source and revision. Supply explicit old-to-new measure IDs
    /// for duration conversions. A new storage unit needs a new URI. Mixing conflicting declarations of
    /// the same identifier blocks even an explicit conversion.</remarks>
    public static MigrationPlan Inspect(BindingManifest manifest, int sourceCatalogRevision,
        IEnumerable<Measure> definitions, IReadOnlyDictionary<MeasureId, MeasureId>? durationMappings = null)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceCatalogRevision);
        ArgumentNullException.ThrowIfNull(definitions);
        var entries = new OrderedDictionary<MeasureId, MigrationEntry>();
        foreach (var original in definitions)
        {
            if (original is null)
            {
                throw new ArgumentException("A measure definition is null.", nameof(definitions));
            }

            if (entries.TryGetValue(original.Id, out var previous))
            {
                if (!Equivalent(previous.Original, original))
                {
                    entries[original.Id] = new(previous.Original, previous.Registration, MigrationStatus.Conflicting);
                }

                continue;
            }

            var destinationId = durationMappings?.GetValueOrDefault(original.Id, original.Id) ?? original.Id;
            entries.Add(original.Id, Classify(original, manifest, destinationId));
        }

        return new(manifest, sourceCatalogRevision, entries);
    }

    private static bool Equivalent(Measure left, Measure right)
    {
        return left.GetType() == right.GetType() && left.Uri.ToString() == right.Uri.ToString() &&
            left.MeasurementLevel == right.MeasurementLevel && left.IsExtensive == right.IsExtensive &&
            left.Unit == right.Unit;
    }

    private static MigrationEntry Classify(Measure original, BindingManifest manifest, MeasureId id)
    {
        if (original.Id != MeasureId.FromUri(original.Uri))
        {
            return new(original, null, MigrationStatus.Conflicting);
        }

        var target = manifest.Find(id);
        if (target is null)
        {
            return new(original, null, MigrationStatus.Unresolved);
        }

        var measure = target.Measure;
        if (!manifest.IsUnique(target) || original.GetType() != measure.GetType() ||
            original.MeasurementLevel != measure.MeasurementLevel || original.IsExtensive != measure.IsExtensive)
        {
            return new(original, target, MigrationStatus.Conflicting);
        }

        if (original.Id == id && Equivalent(original, measure))
        {
            return new(original, target, MigrationStatus.Compatible);
        }

        if (target is not RegisteredMeasure<Amount, decimal> || target.Variable.StorageUnit?.Kind != QuantityKind.Duration)
        {
            return new(original, target, MigrationStatus.Conflicting);
        }

        if (!MeasureBinding.TryGetDurationUnit(original, out var unit))
        {
            return new(original, target, MigrationStatus.Unresolved);
        }

        if (original.Id == id)
        {
            return new(original, target, MigrationStatus.Conflicting);
        }

        return new(original, target, MigrationStatus.Convertible, unit);
    }
}

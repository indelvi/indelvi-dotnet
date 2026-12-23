// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Buffers;
using System.Text;
using System.Text.Json;
using Axiotypic.Measurements;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>A trusted, versioned mapping from shared results to local measures for one source.</summary>
/// <remarks>Build from the application's catalog. The companion JSON file can verify this mapping
/// but cannot select types or supply code. Use a smaller catalog to disambiguate a source.</remarks>
public sealed class BindingManifest
{
    private const int Format = 1;
    private readonly Dictionary<MeasureId, IExchangeRegistration> _bindings;
    private readonly Dictionary<(DefinitionId Definition, string Procedure, string? Scheme), IExchangeRegistration?> _routes = [];
    private readonly HashSet<(DefinitionId Definition, string Procedure)> _procedures = [];

    private BindingManifest(MeasureCatalog catalog, string sourceKey, int catalogRevision)
    {
        SourceKey = sourceKey;
        CatalogRevision = catalogRevision;
        Variables = catalog.Variables;
        _bindings = catalog.Registrations.ToDictionary(r => r.Measure.Id);
        foreach (var binding in _bindings.Values)
        {
            var key = (binding.Variable.Id, binding.ProcedureKey, binding.TargetScheme);
            _ = _procedures.Add((binding.Variable.Id, binding.ProcedureKey));
            // Never use registration order to break a tie.
            if (!_routes.TryAdd(key, binding))
            {
                _routes[key] = null;
            }
        }
    }

    /// <summary>The trusted namespace for record identifiers.</summary>
    public string SourceKey { get; }

    /// <summary>The immutable revision of the local mapping.</summary>
    public int CatalogRevision { get; }

    /// <summary>The exact shared definitions expected by this mapping.</summary>
    public VariableCatalogue Variables { get; }

    /// <summary>Creates a portable mapping using only already registered measures.</summary>
    /// <exception cref="ArgumentException">The source key is blank, the revision is not positive, or a key contains an
    /// unpaired UTF-16 surrogate, which JSON cannot hold.</exception>
    /// <exception cref="JsonException">A definition is not portable.</exception>
    public static BindingManifest Create(MeasureCatalog catalog, string sourceKey, int catalogRevision)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceKey);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(catalogRevision);
        CatalogueJson.CheckPortable(catalog.Variables);
        CheckText(sourceKey, nameof(sourceKey));
        foreach (var binding in catalog.Registrations)
        {
            CheckText(binding.ProcedureKey, nameof(catalog));
            CheckText(binding.TargetScheme, nameof(catalog));
            CheckText(binding.Aggregation.ProtocolKey, nameof(catalog));
        }

        return new(catalog, sourceKey, catalogRevision);
    }

    // The JSON writer replaces an unpaired surrogate, which would give different keys the same manifest.
    private static void CheckText(ReadOnlySpan<char> text, string argument)
    {
        while (!text.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(text, out _, out var length) != OperationStatus.Done)
            {
                throw new ArgumentException("A key in the binding manifest contains an unpaired UTF-16 surrogate.", argument);
            }

            text = text[length..];
        }
    }

    /// <summary>Writes a separate format 1 manifest in measure identifier order, leaving the stream open.</summary>
    public Task WriteAsync(Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        return ExchangeStream.WriteAsync(destination, Serialize(), cancellationToken);
    }

    internal MemoryStream Serialize()
    {
        var content = new MemoryStream();
        using var writer = new Utf8JsonWriter(content);
        writer.WriteStartObject();
        writer.WriteNumber("format", Format);
        writer.WriteString("sourceKey", SourceKey);
        // Sources store this text, so the field keeps its spelling within format 1.
        writer.WriteNumber("catalogueRevision", CatalogRevision);
        writer.WriteStartArray("bindings");
        foreach (var binding in _bindings.Values.OrderBy(b => b.Measure.Id.ToInt64()))
        {
            writer.WriteStartObject();
            writer.WriteNumber("measureId", binding.Measure.Id.ToInt64());
            writer.WriteString("uri", binding.Measure.Uri.ToString());
            writer.WriteNumber("discriminator", (int)binding.Shape.MeasureType);
            writer.WriteString("definitionKey", binding.Variable.Id.Key);
            writer.WriteNumber("definitionRevision", binding.Variable.Id.Revision);
            writer.WriteString("procedureKey", binding.ProcedureKey);
            writer.WriteBoolean("extensive", binding.Measure.IsExtensive);
            writer.WriteString("aggregation", binding.Aggregation.Kind switch
            {
                AggregationKind.Descriptive => "descriptive",
                AggregationKind.DisjointDurations => "disjointDurations",
                AggregationKind.DisjointTrials => "disjointTrials",
                _ => throw new InvalidOperationException("Unknown aggregation rule."),
            });
            if (binding.Aggregation.ProtocolKey is { } protocol)
            {
                writer.WriteString("aggregationProtocol", protocol);
            }

            if (binding.TargetScheme is not null)
            {
                writer.WriteString("targetScheme", binding.TargetScheme);
                writer.WriteString("targetType", binding.TargetKind == MeasurementParameterType.Integer ? "integer" : "text");
                writer.WriteNumber("codecRevision", 1);
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
        writer.Flush();
        content.Position = 0;
        return content;
    }

    /// <summary>Checks the supplied manifest against this trusted snapshot before reading any answers.</summary>
    /// <exception cref="JsonException">The document is invalid, exceeds a limit or describes a different mapping.</exception>
    public Task VerifyAsync(Stream source, int maxBytes, int maxDepth, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDepth);
        return ReadAndVerifyAsync(source, maxBytes, maxDepth, cancellationToken);
    }

    private async Task ReadAndVerifyAsync(Stream source, int maxBytes, int maxDepth, CancellationToken cancellationToken)
    {
        var content = await ExchangeStream.ReadAsync(source, maxBytes, cancellationToken).ConfigureAwait(false);
        if (content.Length > maxBytes)
        {
            throw new JsonException("The binding manifest exceeds its byte limit.");
        }

        Verify(content, maxDepth);
    }

    private void Verify(MemoryStream content, int maxDepth)
    {
        using var reference = JsonDocument.Parse(Serialize());
        try
        {
            using var actual = JsonDocument.Parse(content, new JsonDocumentOptions
            {
                MaxDepth = maxDepth,
                AllowDuplicateProperties = false,
            });
            var root = actual.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("format", out var version) ||
                version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var format) || format != Format)
            {
                throw new JsonException("Expected binding manifest format 1.", "$.format", null, null);
            }

            if (!JsonElement.DeepEquals(root, reference.RootElement))
            {
                throw new JsonException("The binding manifest differs from the trusted mapping.", "$", null, null);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentOutOfRangeException)
        {
            // The parser accepts an escaped lone surrogate and a number with a huge exponent. Comparing them then fails.
            throw new JsonException("The binding manifest contains invalid text or an invalid number.", exception);
        }
    }

    internal IExchangeRegistration? Find(MeasureId id)
    {
        return _bindings.GetValueOrDefault(id);
    }

    internal void Validate(Shared.ObservationDataset dataset)
    {
        foreach (var definition in dataset.Catalogue.Definitions)
        {
            if (!Variables.TryGetDefinition(definition.Id, out var trusted) ||
                !DefinitionCompatibility.Compare(definition, trusted).HasSameRepresentation)
            {
                throw new ArgumentException("The source catalog contains an unknown revision or an incompatible definition.", nameof(dataset));
            }
        }
    }

    internal IExchangeRegistration? Resolve(DefinitionId definition, Shared.ObservationContext context,
        out AssessmentIssue? issue)
    {
        if (context.ProcedureKey is not { } procedure || !_procedures.Contains((definition, procedure)))
        {
            issue = new(AssessmentIssueCodes.ProcedureMismatch, "context.procedureKey", "No registered procedure matches this definition.");
            return null;
        }

        string? scheme = null;
        if (context.TargetKey is { } key)
        {
            var colon = key.IndexOf(':', StringComparison.Ordinal);
            scheme = colon > 0 ? key[..colon] : string.Empty;
        }

        if (!_routes.TryGetValue((definition, procedure, scheme), out var registration))
        {
            issue = new(AssessmentIssueCodes.InvalidTarget, "context.targetKey", "The target scheme does not match the procedure.");
            return null;
        }

        issue = registration is null
            ? new(AssessmentIssueCodes.AmbiguousBinding, "definition", "More than one local binding matches this row.")
            : null;
        return registration;
    }

    internal bool IsUnique(IExchangeRegistration registration)
    {
        return _routes[(registration.Variable.Id, registration.ProcedureKey, registration.TargetScheme)] is not null;
    }
}

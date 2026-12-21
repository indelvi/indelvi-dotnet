// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using System.Text.Json;
using Axiotypic.Measurements;
using Shared = Axiotypic.Observations;

namespace Indelvi.Observations;

/// <summary>A trusted, versioned mapping from shared results to local measures for one source.</summary>
/// <remarks>Build from the application's catalogue. The companion JSON file can verify this mapping
/// but cannot select types or supply code. Use a smaller catalogue to disambiguate a source.</remarks>
public sealed class BindingManifest
{
    private const int Format = 1;
    private readonly Dictionary<MeasureId, IExchangeRegistration> _bindings;
    private readonly Dictionary<(DefinitionId Definition, string Procedure, string? Scheme), IExchangeRegistration?> _routes = [];
    private readonly HashSet<(DefinitionId Definition, string Procedure)> _procedures = [];

    private BindingManifest(MeasureCatalogue catalogue, string sourceKey, int catalogueRevision)
    {
        SourceKey = sourceKey;
        CatalogueRevision = catalogueRevision;
        Variables = catalogue.Variables;
        _bindings = catalogue.Registrations.ToDictionary(r => r.Measure.Id);
        foreach (var binding in _bindings.Values)
        {
            var key = (binding.Variable.Id, binding.ProcedureKey, binding.TargetScheme);
            _procedures.Add((binding.Variable.Id, binding.ProcedureKey));
            // Never use registration order to break a tie.
            if (!_routes.TryAdd(key, binding)) _routes[key] = null;
        }
    }

    /// <summary>The trusted namespace for record identifiers.</summary>
    public string SourceKey { get; }

    /// <summary>The immutable revision of the local mapping.</summary>
    public int CatalogueRevision { get; }

    /// <summary>The exact shared definitions expected by this mapping.</summary>
    public VariableCatalogue Variables { get; }

    /// <summary>Creates a portable mapping using only already registered measures.</summary>
    public static BindingManifest Create(MeasureCatalogue catalogue, string sourceKey, int catalogueRevision)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceKey);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(catalogueRevision);
        CatalogueJson.CheckPortable(catalogue.Variables);
        return new(catalogue, sourceKey, catalogueRevision);
    }

    /// <summary>Writes a separate format 1 manifest in measure identifier order, leaving the stream open.</summary>
    public void Write(Stream destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        using var writer = new Utf8JsonWriter(destination);
        writer.WriteStartObject();
        writer.WriteNumber("format", Format);
        writer.WriteString("sourceKey", SourceKey);
        writer.WriteNumber("catalogueRevision", CatalogueRevision);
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
    }

    /// <summary>Checks the supplied manifest against this trusted snapshot before reading any answers.</summary>
    /// <exception cref="JsonException">The document is invalid, exceeds a limit or describes a different mapping.</exception>
    public void Verify(Stream source, int maxBytes, int maxDepth)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDepth);
        using var buffer = new MemoryStream();
        Span<byte> block = stackalloc byte[4096];
        while (buffer.Length < maxBytes)
        {
            int count = source.Read(block[..Math.Min(block.Length, maxBytes - (int)buffer.Length)]);
            if (count == 0) break;
            buffer.Write(block[..count]);
        }

        if (buffer.Length == maxBytes && source.ReadByte() != -1)
        {
            throw new JsonException("The binding manifest exceeds its byte limit.");
        }

        buffer.Position = 0;
        using var expected = new MemoryStream();
        Write(expected);
        expected.Position = 0;
        using var reference = JsonDocument.Parse(expected);
        try
        {
            using var actual = JsonDocument.Parse(buffer, new JsonDocumentOptions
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
        catch (InvalidOperationException exception)
        {
            // The parser accepts an escaped lone surrogate, then fails when that text is read.
            throw new JsonException("The binding manifest contains invalid text.", exception);
        }
    }

    internal IExchangeRegistration? Find(MeasureId id) => _bindings.GetValueOrDefault(id);

    internal void Validate(Shared.ObservationDataset dataset)
    {
        foreach (var definition in dataset.Catalogue.Definitions)
        {
            if (!Variables.TryGetDefinition(definition.Id, out var trusted) ||
                !DefinitionCompatibility.Compare(definition, trusted).HasSameRepresentation)
            {
                throw new ArgumentException("The source catalogue contains an unknown revision or an incompatible definition.", nameof(dataset));
            }
        }
    }

    internal IExchangeRegistration? Resolve(DefinitionId definition, Shared.ObservationContext context,
        out AssessmentIssue? issue)
    {
        if (context.ProcedureKey is not { } procedure || !_procedures.Contains((definition, procedure)))
        {
            issue = new("ProcedureMismatch", "context.procedureKey", "No registered procedure matches this definition.");
            return null;
        }

        string? scheme = null;
        if (context.TargetKey is { } key)
        {
            int colon = key.IndexOf(':', StringComparison.Ordinal);
            scheme = colon > 0 ? key[..colon] : string.Empty;
        }

        if (!_routes.TryGetValue((definition, procedure, scheme), out var registration))
        {
            issue = new("InvalidTarget", "context.targetKey", "The target scheme does not match the procedure.");
            return null;
        }

        issue = registration is null
            ? new("AmbiguousBinding", "definition", "More than one local binding matches this row.")
            : null;
        return registration;
    }

    internal bool IsUnique(IExchangeRegistration registration) =>
        _routes[(registration.Variable.Id, registration.ProcedureKey, registration.TargetScheme)] is not null;
}

// Licensed to Indelvi under one or more agreements.
// Indelvi licenses this file to you under the MIT license.

using Axiotypic.Measurements;

namespace Indelvi.Observations;

/// <summary>
/// Compares the definitions of shared answers with a registered one. Every row of a batch has the same instance of
/// its definition, so this remembers the last match rather than compare the whole definition for each row.
/// </summary>
internal sealed class DefinitionMatcher<T> where T : notnull
{
    private readonly VariableDefinition<T> _registered;

    // Definitions are immutable. If threads race here, one of them only compares again.
    private VariableDefinition<T> _matched;

    public DefinitionMatcher(VariableDefinition<T> registered)
    {
        _registered = _matched = registered;
    }

    public bool Matches(VariableDefinition<T> definition)
    {
        if (ReferenceEquals(definition, _matched))
        {
            return true;
        }

        var match = DefinitionCompatibility.Compare(_registered, definition);
        if (!match.HasSameId || !match.HasSameRepresentation)
        {
            return false;
        }

        _matched = definition;
        return true;
    }
}

using System.ComponentModel.Composition;
using DevToys.Api;

namespace ScientificTools;

/// <summary>
/// Lets DevToys find the resources (localized strings, fonts) of this assembly.
/// </summary>
[Export(typeof(IResourceAssemblyIdentifier))]
[Name(nameof(ScientificToolsResourceAssemblyIdentifier))]
internal sealed class ScientificToolsResourceAssemblyIdentifier : IResourceAssemblyIdentifier
{
    /// <inheritdoc />
    public ValueTask<FontDefinition[]> GetFontDefinitionsAsync()
    {
        // The tool only uses the FluentSystemIcons font, which DevToys provides.
        return ValueTask.FromResult(Array.Empty<FontDefinition>());
    }
}

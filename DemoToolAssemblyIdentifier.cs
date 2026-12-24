using DevToys.Api;
using System.ComponentModel.Composition;

namespace DemoTool;

[Export(typeof(IResourceAssemblyIdentifier))]
[Name(nameof(DemoToolAssemblyIdentifier))]
internal sealed class DemoToolAssemblyIdentifier : IResourceAssemblyIdentifier
{
    public ValueTask<FontDefinition[]> GetFontDefinitionsAsync()
    {
         return ValueTask.FromResult(Array.Empty<FontDefinition>());
    }

}

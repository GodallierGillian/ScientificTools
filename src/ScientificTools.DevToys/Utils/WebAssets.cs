using System.Collections.Concurrent;
using System.Reflection;
using System.Text;

namespace ScientificTools.Utils;

/// <summary>
/// Reads the files of <c>Assets/Web</c>, embedded in the assembly.
/// </summary>
internal static class WebAssets
{
    private const string ResourcePrefix = "ScientificTools.Assets.Web.";
    private static readonly ConcurrentDictionary<string, string> Cache = new(StringComparer.Ordinal);

    /// <summary>
    /// Reads a file, once.
    /// </summary>
    /// <param name="fileName">The file name in <c>Assets/Web</c>.</param>
    public static string Load(string fileName) => Cache.GetOrAdd(fileName, static name =>
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourcePrefix + name)
            ?? throw new InvalidOperationException($"Embedded resource '{name}' not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    });
}

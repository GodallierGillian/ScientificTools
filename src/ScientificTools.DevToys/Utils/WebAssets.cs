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
    /// Reads a page with its style and scripts inlined: <c>name.html</c>, <c>name.css</c>, <c>expression-input.js</c> and <c>name.js</c>.
    /// </summary>
    /// <param name="name">The name shared by the files of the page.</param>
    public static string LoadPage(string name)
        => Load(name + ".html")
            .Replace("/*__STYLE__*/", Load(name + ".css"), StringComparison.Ordinal)
            .Replace("/*__INPUT__*/", Load("expression-input.js"), StringComparison.Ordinal)
            .Replace("/*__SCRIPT__*/", Load(name + ".js"), StringComparison.Ordinal);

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

using System.Reflection;
using System.Text;
using System.Text.Json;
using ScientificTools.Models;

namespace ScientificTools.Core.Graphing;

/// <summary>
/// Localized texts displayed inside the interactive plotter.
/// </summary>
/// <param name="Root">Label of roots.</param>
/// <param name="YIntercept">Label of y-intercepts.</param>
/// <param name="Minimum">Label of local minima.</param>
/// <param name="Maximum">Label of local maxima.</param>
/// <param name="Intersection">Label of intersections.</param>
/// <param name="Hint">Help text about mouse interactions.</param>
/// <param name="NoFunction">Text displayed when nothing is plotted.</param>
internal sealed record PlotterTexts(
    string Root,
    string YIntercept,
    string Minimum,
    string Maximum,
    string Intersection,
    string Hint,
    string NoFunction);

/// <summary>
/// Builds the self-contained HTML page of the interactive plotter (no network access: scripts and styles are inlined).
/// </summary>
internal static class GraphHtmlBuilder
{
    private const string ResourcePrefix = "ScientificTools.Assets.Web.";
    private static readonly Lazy<string> Template = new(() => LoadAsset("plotter.html"));
    private static readonly Lazy<string> Script = new(() => LoadAsset("plotter.js"));
    private static readonly Lazy<string> Style = new(() => LoadAsset("plotter.css"));

    /// <summary>
    /// Builds the page.
    /// </summary>
    /// <param name="functions">The curves to plot.</param>
    /// <param name="viewport">The initial visible region.</param>
    /// <param name="theme">The colors.</param>
    /// <param name="angleUnit">The unit of trigonometric functions.</param>
    /// <param name="showPoints">Whether remarkable points are highlighted.</param>
    /// <param name="texts">The localized texts.</param>
    /// <param name="fallbackSvg">A static image of the graph, shown if the interactive plot cannot start.</param>
    /// <param name="equalScale">Whether the view is widened so that both axes have the same scale.</param>
    /// <returns>The HTML document.</returns>
    public static string Build(
        IReadOnlyList<CompiledPlotFunction> functions,
        Viewport viewport,
        PlotTheme theme,
        AngleUnit angleUnit,
        bool showPoints,
        PlotterTexts texts,
        string fallbackSvg = "",
        bool equalScale = false)
    {
        ArgumentNullException.ThrowIfNull(functions);
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(texts);

        var config = new
        {
            viewport = new { xMin = viewport.XMin, xMax = viewport.XMax, yMin = viewport.YMin, yMax = viewport.YMax },
            theme,
            degrees = angleUnit == AngleUnit.Degrees,
            showPoints,
            equalScale,
            texts,

            // The stored zoom/pan is only restored while the bounds chosen in the tool stay the same.
            viewKey = FormattableString.Invariant($"{viewport.XMin}|{viewport.XMax}|{viewport.YMin}|{viewport.YMax}"),
        };

        // JSON serialization escapes '<', '>' and '&', so user labels cannot close the script element.
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var script = new StringBuilder();
        script.Append("window.PLOT_CONFIG = ").Append(JsonSerializer.Serialize(config, options)).Append(";\n");
        script.Append("window.PLOT_FUNCTIONS = [\n");
        foreach (CompiledPlotFunction function in functions.Where(f => f.IsVisible))
        {
            // function.JavaScript only contains numbers, 'x', 'y', operators and runtime calls (see JavaScriptEmitter).
            script.Append("  { name: ").Append(JsonSerializer.Serialize(function.Name))
                .Append(", label: ").Append(JsonSerializer.Serialize(function.Label))
                .Append(", color: ").Append(JsonSerializer.Serialize(function.Color))
                .Append(", width: ").Append(function.Thickness.ToString("R", System.Globalization.CultureInfo.InvariantCulture))
                .Append(function.IsEquation ? ", g: function (x, y) { return " : ", f: function (x) { return ").Append(function.JavaScript).Append("; } },\n");
        }

        script.Append("];\n");

        // User data is inserted last, so that its content is never searched for placeholders.
        return Template.Value
            .Replace("/*__STYLE__*/", Style.Value, StringComparison.Ordinal)
            .Replace("/*__SCRIPT__*/", Script.Value, StringComparison.Ordinal)
            .Replace("/*__DATA__*/", script.ToString(), StringComparison.Ordinal)
            .Replace("<!--__FALLBACK__-->", fallbackSvg, StringComparison.Ordinal);
    }

    /// <summary>
    /// Reads an embedded web asset.
    /// </summary>
    /// <param name="fileName">The file name in <c>Assets/Web</c>.</param>
    internal static string LoadAsset(string fileName)
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourcePrefix + fileName)
            ?? throw new InvalidOperationException($"Embedded resource '{fileName}' not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}

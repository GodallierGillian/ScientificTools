namespace ScientificTools.Models.Graphing;

/// <summary>
/// Colors used to draw the graph background, grid, axes and labels.
/// </summary>
/// <param name="Background">Background color.</param>
/// <param name="MinorGrid">Color of the secondary grid lines.</param>
/// <param name="MajorGrid">Color of the main grid lines.</param>
/// <param name="Axis">Color of the x and y axes.</param>
/// <param name="Text">Color of tick labels and legend.</param>
internal sealed record PlotTheme(string Background, string MinorGrid, string MajorGrid, string Axis, string Text)
{
    /// <summary>
    /// Light theme, also used for exported images.
    /// </summary>
    public static PlotTheme Light { get; } = new("#ffffff", "#f0f0f0", "#d9d9d9", "#404040", "#303030");

    /// <summary>
    /// Dark theme, matching DevToys' dark mode.
    /// </summary>
    public static PlotTheme Dark { get; } = new("#1e1e1e", "#272727", "#3a3a3a", "#c8c8c8", "#e0e0e0");
}

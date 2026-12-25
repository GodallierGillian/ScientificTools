using ScientificTools.Core.Graphing.Compilation;
using ScientificTools.Models;
using ScientificTools.Models.Graphing;

namespace ScientificTools.Core.Graphing.Rendering;

/// <summary>
/// Everything needed to draw a graph.
/// </summary>
/// <param name="Functions">The curves (hidden ones are skipped).</param>
/// <param name="Points">The remarkable points to highlight.</param>
/// <param name="Viewport">The visible region.</param>
/// <param name="Theme">The colors.</param>
/// <param name="DescribePoint">Optional localized description of a point, used as tooltip and label.</param>
internal sealed record PlotScene(
    IReadOnlyList<CompiledPlotFunction> Functions,
    IReadOnlyList<PointOfInterest> Points,
    Viewport Viewport,
    PlotTheme Theme,
    Func<PointOfInterest, string>? DescribePoint = null);

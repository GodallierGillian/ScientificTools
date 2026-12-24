using ScientificTools.Utils.Constants;

namespace ScientificTools.Core.Graphing;

/// <summary>
/// A curve ready to be analyzed and drawn.
/// </summary>
/// <param name="Name">The function name, e.g. <c>f</c>.</param>
/// <param name="Label">The display label, e.g. <c>f(x) = x^2</c>.</param>
/// <param name="Color">The CSS hexadecimal color of the curve.</param>
/// <param name="IsVisible">Whether the curve is drawn and analyzed.</param>
/// <param name="Evaluate">The compiled function (returns NaN outside of its domain).</param>
/// <param name="Thickness">The line width of the curve, in pixels.</param>
/// <param name="JavaScript">The equivalent JavaScript expression of the free variable <c>x</c>, used by the interactive plotter.</param>
internal sealed record CompiledPlotFunction(
    string Name,
    string Label,
    string Color,
    bool IsVisible,
    Func<double, double> Evaluate,
    string JavaScript,
    double Thickness = AppConstants.DefaultCurveThickness);

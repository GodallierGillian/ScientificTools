using ScientificTools.Utils.Constants;

namespace ScientificTools.Core.Graphing.Compilation;

/// <summary>
/// A curve ready to be analyzed and drawn.
/// </summary>
/// <param name="Name">The function name, e.g. <c>f</c>.</param>
/// <param name="Label">The display label, e.g. <c>f(x) = x^2</c>.</param>
/// <param name="Color">The CSS hexadecimal color of the curve.</param>
/// <param name="IsVisible">Whether the curve is drawn and analyzed.</param>
/// <param name="Evaluate">The compiled function (returns NaN outside of its domain, and everywhere for an equation).</param>
/// <param name="Thickness">The line width of the curve, in pixels.</param>
/// <param name="JavaScript">The equivalent JavaScript expression of the free variable <c>x</c>, used by the interactive plotter. It also uses <c>y</c> for an equation.</param>
/// <param name="Implicit">For an equation such as <c>x^2 + y^2 = 1</c>, the function F(x, y) which is zero on the curve; otherwise <see langword="null"/>.</param>
internal sealed record CompiledPlotFunction(
    string Name,
    string Label,
    string Color,
    bool IsVisible,
    Func<double, double> Evaluate,
    string JavaScript,
    double Thickness = AppConstants.DefaultCurveThickness,
    Func<double, double, double>? Implicit = null)
{
    /// <summary>Gets whether the curve is defined by an equation instead of a function of x.</summary>
    public bool IsEquation => Implicit is not null;
}

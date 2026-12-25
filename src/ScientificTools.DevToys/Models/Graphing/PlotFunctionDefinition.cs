using ScientificTools.Utils.Constants;

namespace ScientificTools.Models.Graphing;

/// <summary>
/// A curve typed by the user in the plotter panel.
/// </summary>
/// <param name="DefaultName">The name used when the input does not define one (e.g. <c>f</c>).</param>
/// <param name="Input">The raw text, e.g. <c>f(x) = x * log2(x)</c>, <c>y = x^2</c> or <c>sin(x)</c>.</param>
/// <param name="Color">The CSS hexadecimal color of the curve, e.g. <c>#1f77b4</c>.</param>
/// <param name="IsVisible">Whether the curve is drawn.</param>
/// <param name="Thickness">The line width of the curve, in pixels.</param>
internal sealed record PlotFunctionDefinition(
    string DefaultName,
    string Input,
    string Color,
    bool IsVisible,
    double Thickness = AppConstants.DefaultCurveThickness);

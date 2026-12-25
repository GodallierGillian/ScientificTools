using ScientificTools.Core.Graphing;
using ScientificTools.Core.Graphing.Compilation;
using ScientificTools.Core.Graphing.Export;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Models.Graphing;

namespace ScientificTools.Tests.Core.Graphing;

public class CurveThicknessTests
{
    private static CompiledPlotFunction Compile(double thickness)
        => PlotFunctionCompiler.Compile(
            new PlotFunctionDefinition("f", "x^2", "#2f7ed8", IsVisible: true, thickness),
            new Dictionary<string, double>(),
            AngleUnit.Radians);

    [Theory]
    [InlineData(4, 4)]
    [InlineData(0, 0.5)]
    [InlineData(100, 8)]
    public void Compile_ClampsThickness(double thickness, double expected)
        => Assert.Equal(expected, Compile(thickness).Thickness);

    [Fact]
    public void Compile_DefaultThickness_IsUnchanged()
        => Assert.Equal(2.5, PlotFunctionCompiler.Compile(
            new PlotFunctionDefinition("f", "x", "#2f7ed8", IsVisible: true),
            new Dictionary<string, double>(),
            AngleUnit.Radians).Thickness);

    [Fact]
    public void GraphHtml_PassesThicknessToPlotter()
    {
        var texts = new PlotterTexts("r", "y", "min", "max", "i", "hint", "none");

        string html = GraphHtmlBuilder.Build([Compile(5.5)], Viewport.Default, PlotTheme.Dark, AngleUnit.Radians, showPoints: false, texts);

        Assert.Contains("width: 5.5", html);
    }
}

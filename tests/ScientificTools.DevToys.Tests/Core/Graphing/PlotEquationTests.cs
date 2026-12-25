using ScientificTools.Core.Graphing;
using ScientificTools.Core.Graphing.Analysis;
using ScientificTools.Core.Graphing.Compilation;
using ScientificTools.Core.Graphing.Export;
using ScientificTools.Core.Graphing.Rendering;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Models.Graphing;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Tests.Core.Graphing;

/// <summary>
/// Curves defined by an equation of x and y, or by calling another curve.
/// </summary>
public class PlotEquationTests
{
    private static readonly Dictionary<string, double> NoVariables = [];

    private static CompiledPlotFunction[] Compile(Dictionary<string, double> variables, params string[] inputs)
    {
        PlotFunctionDefinition[] definitions = inputs
            .Select((input, i) => new PlotFunctionDefinition(PlotColors.DefaultNames[i], input, PlotColors.GetColor(i), IsVisible: true))
            .ToArray();
        IReadOnlyDictionary<string, PlotFunctionBody> callable = PlotFunctionCompiler.CollectFunctions(definitions, variables);
        return definitions.Select(d => PlotFunctionCompiler.Compile(d, variables, AngleUnit.Radians, callable)).ToArray();
    }

    private static CompiledPlotFunction[] Compile(params string[] inputs) => Compile(NoVariables, inputs);

    private static ExpressionErrorCode ErrorOf(params string[] inputs) => Assert.Throws<ExpressionException>(() => Compile(inputs)).Code;

    [Theory]
    [InlineData("1=y^2+x^2")]
    [InlineData("x^2 + y^2 = 1")]
    [InlineData("y^2 = 1 - x^2")]
    public void Circle_IsTracedAsOneClosedLine(string input)
    {
        CompiledPlotFunction circle = Compile(input).Single();

        Assert.True(circle.IsEquation);
        Assert.Equal(input, circle.Label);
        IReadOnlyList<(double X, double Y)> line = Assert.Single(ImplicitCurveTracer.Trace(circle.Implicit!, new Viewport(-2, 2, -2, 2), 101, 101));
        Assert.True(line.Count > 100);
        Assert.Equal(line[0], line[^1]);
        Assert.All(line, p => Assert.Equal(1, Math.Sqrt((p.X * p.X) + (p.Y * p.Y)), 6));
    }

    [Fact]
    public void Tracer_IgnoresPoles()
    {
        // The two branches of x * y = 1 only; 1 / x = 0 has no solution although its sign changes at 0.
        CompiledPlotFunction[] curves = Compile("x * y = 1", "1 / x = 0");

        Assert.Equal(2, ImplicitCurveTracer.Trace(curves[0].Implicit!, Viewport.Default, 101, 101).Count);
        Assert.Empty(ImplicitCurveTracer.Trace(curves[1].Implicit!, Viewport.Default, 101, 101));
    }

    [Theory]
    [InlineData("x = 3")]
    [InlineData("x = y^2")]
    [InlineData("y = x + sin(y)")]
    [InlineData("(x - 1)^2 + y^2 = 4")]
    public void EquationForms_AreRecognized(string input) => Assert.True(Compile(input).Single().IsEquation);

    [Theory]
    [InlineData("y = x^2")]
    [InlineData("g = x / 2")]
    [InlineData("f(x) = sin(x)")]
    [InlineData("x^2")]
    public void FunctionForms_StayFunctions(string input) => Assert.False(Compile(input).Single().IsEquation);

    [Fact]
    public void CalculatorVariable_CanBeTheLeftSideOfAnEquation()
    {
        CompiledPlotFunction curve = Compile(new Dictionary<string, double> { ["r"] = 4 }, "r = x^2 + y^2").Single();

        Assert.True(curve.IsEquation);
        Assert.Equal(0, curve.Implicit!(2, 0), 12);
    }

    [Fact]
    public void Curve_CanCallAnotherOne()
    {
        CompiledPlotFunction[] curves = Compile("g(x) + 1", "g(t) = t^2", "h(x) = f(g(x - 1))", "y^2 = g(x)");

        Assert.Equal(10, curves[0].Evaluate(3), 12);
        Assert.Equal(17, curves[2].Evaluate(3), 12);
        Assert.Equal(0, curves[3].Implicit!(3, -3), 12);
        Assert.DoesNotContain("g(", curves[0].JavaScript, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidDefinitions_AreReported()
    {
        Assert.Equal(ExpressionErrorCode.CircularDefinition, ErrorOf("g(x) + 1", "f(x) * 2"));
        Assert.Equal(ExpressionErrorCode.CircularDefinition, ErrorOf("f(x) = f(x - 1)"));
        Assert.Equal(ExpressionErrorCode.WrongArgumentCount, ErrorOf("x", "f(x, 2)"));
        Assert.Equal(ExpressionErrorCode.UnknownFunction, ErrorOf("k(x)"));
        Assert.Equal(ExpressionErrorCode.UnknownVariable, ErrorOf("x^2 + z^2 = 1"));
        Assert.Equal(ExpressionErrorCode.UnexpectedEnd, ErrorOf("x^2 + y^2 ="));
        Assert.Equal(
            ExpressionErrorCode.DefinitionTooLarge,
            ErrorOf("x+x+x+x+x+x+x+x", "f(f(f(x)))", "g(g(g(x)))"));
    }

    [Fact]
    public void Equation_HasAxisCrossings()
    {
        IReadOnlyList<PointOfInterest> points = FunctionAnalyzer.Analyze(Compile("(x - 1)^2 + y^2 = 4"), Viewport.Default);

        Assert.Equal([-1.0, 3.0], points.Where(p => p.Kind == PointOfInterestKind.Root).Select(p => Math.Round(p.X, 9)));
        Assert.Equal(
            [-Math.Round(Math.Sqrt(3), 9), Math.Round(Math.Sqrt(3), 9)],
            points.Where(p => p.Kind == PointOfInterestKind.YIntercept).Select(p => Math.Round(p.Y, 9)));
        Assert.Equal(4, points.Count);
    }

    [Theory]
    [InlineData("x")]
    [InlineData("y = x + 0 * y")]
    [InlineData("x - y = 0")]
    public void CircleAndLine_IntersectTwice(string line)
    {
        PointOfInterest[] points = FunctionAnalyzer.Analyze(Compile("x^2 + y^2 = 8", line), Viewport.Default)
            .Where(p => p.Kind == PointOfInterestKind.Intersection)
            .OrderBy(p => p.X)
            .ToArray();

        Assert.Equal(2, points.Length);
        Assert.Equal(-2, points[0].X, 8);
        Assert.Equal(-2, points[0].Y, 8);
        Assert.Equal(2, points[1].X, 8);
        Assert.Equal(2, points[1].Y, 8);
        Assert.Equal("g", points[0].OtherFunctionName);
    }

    [Fact]
    public void Extremum_AtTheOrigin_IsExactlyZero()
    {
        PointOfInterest minimum = FunctionAnalyzer.Analyze(Compile("x^2"), Viewport.Default).Single(p => p.Kind == PointOfInterestKind.LocalMinimum);

        Assert.Equal((0, 0), (minimum.X, minimum.Y));
    }

    [Fact]
    public void FitScale_GivesBothAxesTheSameScale()
    {
        Viewport fitted = Viewport.Default.FitScale(1200, 800);

        Assert.Equal(new Viewport(-15, 15, -10, 10), fitted);
        Assert.Equal(fitted, fitted.FitScale(1200, 800));
    }

    [Fact]
    public void Exports_ContainTheEquation()
    {
        CompiledPlotFunction[] curves = Compile("x^2 + y^2 = 1");
        var scene = new PlotScene(curves, [], new Viewport(-3, 3, -2, 2), PlotTheme.Light);

        Assert.Contains($"stroke=\"{curves[0].Color}\"", GraphExportService.RenderSvg(scene, 600, 400), StringComparison.Ordinal);
        Assert.NotEmpty(GraphExportService.RenderPng(scene, 600, 400));
    }

    [Fact]
    public void Html_GivesTheEquationToThePlotter()
    {
        string html = GraphHtmlBuilder.Build(
            Compile("x^2 + y^2 = 1"), Viewport.Default, PlotTheme.Light, AngleUnit.Radians, true, new("", "", "", "", "", "", ""), equalScale: true);

        Assert.Contains("g: function (x, y) { return ((Math.pow(x, 2) + Math.pow(y, 2)) - 1); }", html, StringComparison.Ordinal);
        Assert.Contains("\"equalScale\":true", html, StringComparison.Ordinal);
    }
}

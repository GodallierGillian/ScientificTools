using System.Globalization;
using ScientificTools.UI.ScientificCalculator;

namespace ScientificTools.Tests.UI;

public class ScientificCalculatorCommandLineToolTests
{
    private static (int ExitCode, string Output, string Error) Run(
        string expression, bool analyze = false, bool degrees = false, double xMin = -10, double xMax = 10)
    {
        // Messages are checked in English (neutral resources).
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        var tool = new ScientificCalculatorCommandLineTool
        {
            Expression = expression,
            Analyze = analyze,
            Degrees = degrees,
            XMin = xMin,
            XMax = xMax,
        };
        var output = new StringWriter();
        var error = new StringWriter();
        int exitCode = tool.Run(output, error);
        return (exitCode, output.ToString().Trim(), error.ToString().Trim());
    }

    [Fact]
    public void Run_Evaluation_WritesFormattedValue()
    {
        var (exitCode, output, error) = Run("2 * (3 + 4)");

        Assert.Equal(0, exitCode);
        Assert.Equal("14", output);
        Assert.Empty(error);
    }

    [Fact]
    public void Run_Degrees_UsesDegrees()
        => Assert.Equal("1", Run("sin(90)", degrees: true).Output);

    [Fact]
    public void Run_InvalidExpression_ReturnsErrorCode()
    {
        var (exitCode, output, error) = Run("1 +");

        Assert.Equal(1, exitCode);
        Assert.Empty(output);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Run_Analyze_ListsRootsExtremaAndIntercept()
    {
        var (exitCode, output, _) = Run("x^2 - 4", analyze: true);

        string[] lines = output.Split('\n', StringSplitOptions.TrimEntries);
        Assert.Equal(0, exitCode);
        Assert.Equal("f(x) = x^2 - 4", lines[0]);
        Assert.Contains(lines, l => l.Contains("(-2, 0)"));
        Assert.Contains(lines, l => l.Contains("(2, 0)"));
        Assert.Contains(lines, l => l.Contains("(0, -4)"));
    }

    [Fact]
    public void Run_AnalyzeTangent_DoesNotReportAsymptotesAsRoots()
    {
        var (_, output, _) = Run("tan(x)", analyze: true, xMin: -2, xMax: 2);

        string[] points = output.Split('\n', StringSplitOptions.TrimEntries).Skip(1).ToArray();
        Assert.All(points, p => Assert.Contains("(0, 0)", p));
    }

    [Fact]
    public void Run_AnalyzeInvalidBounds_ReturnsErrorCode()
        => Assert.Equal(2, Run("x", analyze: true, xMin: 5, xMax: 1).ExitCode);

    [Fact]
    public void Run_AnalyzeEquation_ListsAxisCrossings()
    {
        var (exitCode, output, _) = Run("x^2 + y^2 = 4", analyze: true);

        Assert.Equal(0, exitCode);
        Assert.Contains("Root (f): (-2, 0)", output, StringComparison.Ordinal);
        Assert.Contains("Y-intercept (f): (0, 2)", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_EquationWithoutAnalyze_Fails()
        => Assert.Equal(ScientificCalculatorCommandLineTool.ExitInvalidExpression, Run("x^2 + y^2 = 4").ExitCode);
}

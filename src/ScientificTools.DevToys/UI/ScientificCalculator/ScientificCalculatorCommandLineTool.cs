using System.ComponentModel.Composition;
using System.Globalization;
using DevToys.Api;
using Microsoft.Extensions.Logging;
using ScientificTools.Core;
using ScientificTools.Core.Graphing;
using ScientificTools.Core.Graphing.Analysis;
using ScientificTools.Core.Graphing.Compilation;
using ScientificTools.Core.Graphing.Rendering;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Models.Graphing;
using ScientificTools.Resources;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;
using ScientificTools.Utils.Formatting;

namespace ScientificTools.UI.ScientificCalculator;

/// <summary>
/// Command line version of the calculator:
/// <c>devtoys.cli calc -e "2 * sin(pi / 4)"</c> or <c>devtoys.cli calc -e "x^2 + y^2 = 1" --analyze</c>.
/// </summary>
[Export(typeof(ICommandLineTool))]
[Name(AppConstants.ToolInternalName)]
[CommandName(
    Name = AppConstants.CliCommandName,
    Alias = AppConstants.CliCommandAlias,
    ResourceManagerBaseName = AppConstants.ResourceManagerBaseName,
    DescriptionResourceName = nameof(Strings.CliDescription))]
internal sealed class ScientificCalculatorCommandLineTool : ICommandLineTool
{
    /// <summary>Exit code of a successful run.</summary>
    internal const int ExitSuccess = 0;

    /// <summary>Exit code when the expression is invalid.</summary>
    internal const int ExitInvalidExpression = 1;

    /// <summary>Exit code when the bounds given to <c>--analyze</c> are invalid.</summary>
    internal const int ExitInvalidBounds = 2;

    /// <summary>Share of the lowest and highest samples ignored when choosing the y range (asymptotes).</summary>
    private const double OutlierFraction = 0.02;

    /// <summary>Gets or sets the expression to evaluate or to analyze.</summary>
    [CommandLineOption(Name = "expression", Alias = "e", IsRequired = true, DescriptionResourceName = nameof(Strings.CliExpressionOption))]
    internal string? Expression { get; set; }

    /// <summary>Gets or sets a value indicating whether trigonometric functions use degrees.</summary>
    [CommandLineOption(Name = "degrees", Alias = "d", DescriptionResourceName = nameof(Strings.CliDegreesOption))]
    internal bool Degrees { get; set; }

    /// <summary>Gets or sets a value indicating whether the expression is a function of x to analyze.</summary>
    [CommandLineOption(Name = "analyze", Alias = "a", DescriptionResourceName = nameof(Strings.CliAnalyzeOption))]
    internal bool Analyze { get; set; }

    /// <summary>Gets or sets the lower bound of x for <see cref="Analyze"/>.</summary>
    [CommandLineOption(Name = "xmin", DescriptionResourceName = nameof(Strings.CliXMinOption))]
    internal double XMin { get; set; } = Viewport.Default.XMin;

    /// <summary>Gets or sets the upper bound of x for <see cref="Analyze"/>.</summary>
    [CommandLineOption(Name = "xmax", DescriptionResourceName = nameof(Strings.CliXMaxOption))]
    internal double XMax { get; set; } = Viewport.Default.XMax;

    /// <inheritdoc />
    public ValueTask<int> InvokeAsync(ILogger logger, CancellationToken cancellationToken)
    {
        int exitCode = Run(Console.Out, Console.Error);
        if (exitCode != ExitSuccess)
        {
            // The expression itself is user input and is not logged.
            logger.LogInformation("Command '{Command}' ended with exit code {ExitCode}.", AppConstants.CliCommandName, exitCode);
        }

        return ValueTask.FromResult(exitCode);
    }

    /// <summary>
    /// Runs the command and writes its result.
    /// </summary>
    /// <param name="output">Receives the result.</param>
    /// <param name="error">Receives error messages.</param>
    /// <returns>The exit code.</returns>
    internal int Run(TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        AngleUnit angleUnit = Degrees ? AngleUnit.Degrees : AngleUnit.Radians;
        try
        {
            return Analyze
                ? RunAnalysis(Expression ?? string.Empty, angleUnit, output, error)
                : RunEvaluation(Expression ?? string.Empty, angleUnit, output);
        }
        catch (ExpressionException ex)
        {
            error.WriteLine(ErrorMessageFormatter.Format(ex));
            return ExitInvalidExpression;
        }
    }

    /// <summary>
    /// Evaluates the expression and writes its value.
    /// </summary>
    private static int RunEvaluation(string expression, AngleUnit angleUnit, TextWriter output)
    {
        var calculator = new CalculatorService { AngleUnit = angleUnit };
        output.WriteLine(calculator.Evaluate(expression, commit: false).FormattedValue);
        return ExitSuccess;
    }

    /// <summary>
    /// Analyzes the expression as a function of x over [XMin, XMax] and writes its remarkable points, by increasing x.
    /// </summary>
    private int RunAnalysis(string expression, AngleUnit angleUnit, TextWriter output, TextWriter error)
    {
        if (!double.IsFinite(XMin) || !double.IsFinite(XMax) || XMax <= XMin)
        {
            error.WriteLine(Strings.InvalidBounds);
            return ExitInvalidBounds;
        }

        var definition = new PlotFunctionDefinition(PlotColors.DefaultNames[0], expression, PlotColors.GetColor(0), IsVisible: true);
        CompiledPlotFunction function = PlotFunctionCompiler.Compile(definition, new Dictionary<string, double>(), angleUnit);

        // Equations are analyzed over the same range on both axes.
        Viewport viewport = function.IsEquation ? new Viewport(XMin, XMax, XMin, XMax) : ChooseViewport(function.Evaluate, XMin, XMax);
        IReadOnlyList<PointOfInterest> points = FunctionAnalyzer.Analyze([function], viewport);

        output.WriteLine(function.Label);
        if (points.Count == 0)
        {
            output.WriteLine(Strings.CliNoPoints);
            return ExitSuccess;
        }

        foreach (PointOfInterest point in points.OrderBy(p => p.X).ThenBy(p => p.Kind))
        {
            output.WriteLine(PointOfInterestFormatter.DescribePoint(point));
        }

        return ExitSuccess;
    }

    /// <summary>
    /// Chooses the y range the way a user would frame the curve: it covers the sampled values,
    /// except the extreme ones, so that an asymptote (e.g. tan at π/2) is seen as a jump and not as a root.
    /// </summary>
    internal static Viewport ChooseViewport(Func<double, double> evaluate, double xMin, double xMax)
    {
        const int sampleCount = AppConstants.AnalysisSampleCount;
        double step = (xMax - xMin) / sampleCount;
        double[] ys = Enumerable.Range(0, sampleCount + 1)
            .Select(i => evaluate(xMin + (i * step)))
            .Where(double.IsFinite)
            .Order()
            .ToArray();

        if (ys.Length == 0)
        {
            return new Viewport(xMin, xMax, Viewport.Default.YMin, Viewport.Default.YMax);
        }

        int skipped = (int)(ys.Length * OutlierFraction);
        double yMin = ys[skipped];
        double yMax = ys[ys.Length - 1 - skipped];
        double margin = Math.Max((yMax - yMin) * 0.1, 1);
        return new Viewport(xMin, xMax, yMin - margin, yMax + margin);
    }
}

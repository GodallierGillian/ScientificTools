using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Parsing;
using ScientificTools.Models;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Graphing;

/// <summary>
/// Turns the text typed in the plotter (<c>f(x) = x * log2(x)</c>, <c>y = x^2</c> or <c>sin(x)</c>) into a
/// <see cref="CompiledPlotFunction"/>.
/// </summary>
internal static class PlotFunctionCompiler
{
    /// <summary>
    /// Compiles a curve definition.
    /// </summary>
    /// <param name="definition">The curve typed by the user.</param>
    /// <param name="variables">The calculator variables, usable in the curve (e.g. <c>rate</c>).</param>
    /// <param name="angleUnit">The unit of trigonometric functions.</param>
    /// <returns>The compiled curve.</returns>
    /// <exception cref="ExpressionException">The definition is invalid.</exception>
    public static CompiledPlotFunction Compile(
        PlotFunctionDefinition definition,
        IReadOnlyDictionary<string, double> variables,
        AngleUnit angleUnit)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(variables);

        ParsedStatement statement = Parser.ParseStatement(definition.Input);

        string name = definition.DefaultName;
        string parameter = AppConstants.PlotParameterName;
        switch (statement.Kind)
        {
            case StatementKind.FunctionDefinition:
                name = statement.TargetName!;
                parameter = statement.ParameterName!;
                break;

            // "y = ..." keeps the default name; "g = ..." names the curve g.
            case StatementKind.VariableAssignment when !string.Equals(statement.TargetName, "y", StringComparison.Ordinal):
                name = statement.TargetName!;
                break;
        }

        if (MathFunctions.IsReservedName(name))
        {
            throw new ExpressionException(ExpressionErrorCode.ReservedName, 0, name);
        }

        if (MathFunctions.IsReservedName(parameter))
        {
            throw new ExpressionException(ExpressionErrorCode.ReservedName, 0, parameter);
        }

        var context = new EvaluationContext(angleUnit, variables, parameter, Strict: false);
        Func<double, double> evaluate = ExpressionCompiler.Compile(statement.Expression, context);
        string javaScript = JavaScriptEmitter.Emit(statement.Expression, parameter, variables);
        string label = $"{name}({parameter}) = {ExtractExpressionText(definition.Input, statement.Kind)}";

        double thickness = Math.Clamp(definition.Thickness, AppConstants.MinCurveThickness, AppConstants.MaxCurveThickness);
        return new CompiledPlotFunction(name, label, definition.Color, definition.IsVisible, evaluate, javaScript, thickness);
    }

    /// <summary>
    /// Returns the right-hand side of a definition, as typed by the user.
    /// </summary>
    private static string ExtractExpressionText(string input, StatementKind kind)
    {
        if (kind == StatementKind.Expression)
        {
            return input.Trim();
        }

        int equals = input.IndexOf('=', StringComparison.Ordinal);
        return input[(equals + 1)..].Trim();
    }
}

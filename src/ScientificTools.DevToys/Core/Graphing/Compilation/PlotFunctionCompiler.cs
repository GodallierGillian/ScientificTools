using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Parsing;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Models.Graphing;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Graphing.Compilation;

/// <summary>
/// Turns the text typed in the plotter into a <see cref="CompiledPlotFunction"/>: a function of x
/// (<c>f(x) = x * log2(x)</c>, <c>y = x^2</c>, <c>sin(x)</c>) or an equation (<c>x^2 + y^2 = 1</c>, <c>x = 3</c>).
/// </summary>
internal static class PlotFunctionCompiler
{
    /// <summary>
    /// Compiles a curve definition.
    /// </summary>
    /// <param name="definition">The curve typed by the user.</param>
    /// <param name="variables">The calculator variables, usable in the curve (e.g. <c>rate</c>).</param>
    /// <param name="angleUnit">The unit of trigonometric functions.</param>
    /// <param name="functions">The functions the curve can call, from <see cref="CollectFunctions"/>.</param>
    /// <returns>The compiled curve.</returns>
    /// <exception cref="ExpressionException">The definition is invalid.</exception>
    public static CompiledPlotFunction Compile(
        PlotFunctionDefinition definition,
        IReadOnlyDictionary<string, double> variables,
        AngleUnit angleUnit,
        IReadOnlyDictionary<string, PlotFunctionBody>? functions = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(variables);

        functions ??= new Dictionary<string, PlotFunctionBody>();
        ParsedStatement statement = Parser.ParseStatement(definition.Input);
        double thickness = Math.Clamp(definition.Thickness, AppConstants.MinCurveThickness, AppConstants.MaxCurveThickness);

        if (GetEquation(statement, variables) is ExpressionNode equation)
        {
            equation = FunctionInliner.Inline(equation, functions, definition.DefaultName);
            var equationContext = new EvaluationContext(
                angleUnit, variables, AppConstants.PlotParameterName, Strict: false, AppConstants.PlotOrdinateName);
            Func<double, double, double> compiled = ExpressionCompiler.CompileWithTwoVariables(equation, equationContext);
            string code = JavaScriptEmitter.Emit(equation, AppConstants.PlotParameterName, variables, AppConstants.PlotOrdinateName);
            return new CompiledPlotFunction(
                definition.DefaultName, definition.Input.Trim(), definition.Color, definition.IsVisible, _ => double.NaN, code, thickness, compiled);
        }

        (string name, string parameter) = GetSignature(statement, definition.DefaultName);
        if (MathFunctions.IsReservedName(name))
        {
            throw new ExpressionException(ExpressionErrorCode.ReservedName, 0, name);
        }

        if (MathFunctions.IsReservedName(parameter))
        {
            throw new ExpressionException(ExpressionErrorCode.ReservedName, 0, parameter);
        }

        ExpressionNode expression = FunctionInliner.Inline(statement.Expression, functions, name);
        var context = new EvaluationContext(angleUnit, variables, parameter, Strict: false);
        Func<double, double> evaluate = ExpressionCompiler.Compile(expression, context);
        string javaScript = JavaScriptEmitter.Emit(expression, parameter, variables);
        string label = $"{name}({parameter}) = {ExtractExpressionText(definition.Input, statement.Kind)}";
        return new CompiledPlotFunction(name, label, definition.Color, definition.IsVisible, evaluate, javaScript, thickness);
    }

    /// <summary>
    /// Lists the functions of x among the curves, so that a curve can call another one, e.g. <c>g(x) = f(x) + 1</c>.
    /// Invalid definitions are skipped, and the first one wins when several have the same name.
    /// </summary>
    /// <param name="definitions">The curves typed by the user, hidden ones included.</param>
    /// <param name="variables">The calculator variables.</param>
    public static IReadOnlyDictionary<string, PlotFunctionBody> CollectFunctions(
        IEnumerable<PlotFunctionDefinition> definitions,
        IReadOnlyDictionary<string, double> variables)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        var functions = new Dictionary<string, PlotFunctionBody>(StringComparer.Ordinal);
        foreach (PlotFunctionDefinition definition in definitions)
        {
            try
            {
                ParsedStatement statement = Parser.ParseStatement(definition.Input);
                if (GetEquation(statement, variables) is null)
                {
                    (string name, string parameter) = GetSignature(statement, definition.DefaultName);
                    functions.TryAdd(name, new PlotFunctionBody(parameter, statement.Expression));
                }
            }
            catch (ExpressionException)
            {
                // Reported when the curve itself is compiled.
            }
        }

        return functions;
    }

    /// <summary>
    /// Returns the function F(x, y) of an equation F(x, y) = 0, or <see langword="null"/> for a function of x.
    /// </summary>
    /// <remarks>
    /// The parser reads "name = expression" as an assignment. It is an equation for <c>x = 3</c>, <c>y = x + sin(y)</c>
    /// and, when <c>a</c> is a variable of the calculator, for <c>a = x^2 + y^2</c>.
    /// </remarks>
    private static ExpressionNode? GetEquation(ParsedStatement statement, IReadOnlyDictionary<string, double> variables)
    {
        switch (statement.Kind)
        {
            case StatementKind.Equation:
                return statement.Expression;

            case StatementKind.VariableAssignment:
                string target = statement.TargetName!;
                bool isEquation = target == AppConstants.PlotParameterName
                    || ((target == AppConstants.PlotOrdinateName || variables.ContainsKey(target))
                        && UsesVariable(statement.Expression, AppConstants.PlotOrdinateName));
                return isEquation ? new BinaryNode(BinaryOperator.Subtract, new VariableNode(target, 0), statement.Expression) : null;

            default:
                return null;
        }
    }

    /// <summary>
    /// Gets the name and the parameter of a function of x.
    /// </summary>
    private static (string Name, string Parameter) GetSignature(ParsedStatement statement, string defaultName) => statement.Kind switch
    {
        StatementKind.FunctionDefinition => (statement.TargetName!, statement.ParameterName!),

        // "y = ..." keeps the default name; "g = ..." names the curve g.
        StatementKind.VariableAssignment when statement.TargetName != AppConstants.PlotOrdinateName
            => (statement.TargetName!, AppConstants.PlotParameterName),
        _ => (defaultName, AppConstants.PlotParameterName),
    };

    /// <summary>
    /// Gets whether an expression uses a variable.
    /// </summary>
    private static bool UsesVariable(ExpressionNode node, string name) => node switch
    {
        VariableNode variable => variable.Name == name,
        UnaryNode unary => UsesVariable(unary.Operand, name),
        BinaryNode binary => UsesVariable(binary.Left, name) || UsesVariable(binary.Right, name),
        FunctionCallNode call => call.Arguments.Any(a => UsesVariable(a, name)),
        _ => false,
    };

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

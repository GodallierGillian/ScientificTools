using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Parsing;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core;

/// <summary>
/// Stateful calculator session: evaluates statements, keeps user variables, the previous result (<c>ans</c>)
/// and the history of committed calculations.
/// </summary>
internal sealed class CalculatorService
{
    private readonly Dictionary<string, double> _variables = new(StringComparer.Ordinal);
    private readonly List<HistoryEntry> _history = [];

    /// <summary>
    /// Gets or sets the unit used by trigonometric functions.
    /// </summary>
    public AngleUnit AngleUnit { get; set; } = AngleUnit.Radians;

    /// <summary>
    /// Gets the result of the last committed calculation (0 at the start of the session).
    /// </summary>
    public double Answer { get; private set; }

    /// <summary>
    /// Gets the user variables, by name (<c>ans</c> excluded).
    /// </summary>
    public IReadOnlyDictionary<string, double> Variables => _variables;

    /// <summary>
    /// Gets the committed calculations, most recent first.
    /// </summary>
    public IReadOnlyList<HistoryEntry> History => _history;

    /// <summary>
    /// Evaluates a statement such as <c>2 * sin(pi / 4)</c> or <c>rate = 0.05</c>.
    /// </summary>
    /// <param name="input">The statement typed by the user.</param>
    /// <param name="commit">
    /// When <see langword="true"/>, the result updates <c>ans</c>, the assigned variable and the history.
    /// When <see langword="false"/>, the session is left untouched (live preview while typing).
    /// </param>
    /// <returns>The result of the statement.</returns>
    /// <exception cref="ExpressionException">The statement is invalid.</exception>
    public CalculationResult Evaluate(string input, bool commit)
    {
        ArgumentNullException.ThrowIfNull(input);

        ParsedStatement statement = Parser.ParseStatement(input);
        if (statement.Kind == StatementKind.FunctionDefinition)
        {
            throw new ExpressionException(ExpressionErrorCode.FunctionDefinitionNotAllowed, 0, statement.TargetName);
        }

        if (statement.Kind == StatementKind.Equation)
        {
            throw new ExpressionException(ExpressionErrorCode.EquationNotAllowed);
        }

        if (statement.Kind == StatementKind.VariableAssignment && MathFunctions.IsReservedName(statement.TargetName!))
        {
            throw new ExpressionException(ExpressionErrorCode.ReservedName, 0, statement.TargetName);
        }

        double value = ExpressionCompiler.Evaluate(statement.Expression, CreateContext());
        var result = new CalculationResult(value, NumberFormatter.Format(value), statement.TargetName);

        if (commit)
        {
            Answer = value;
            if (statement.TargetName is not null)
            {
                _variables[statement.TargetName] = value;
            }

            _history.Insert(0, new HistoryEntry(input.Trim(), value, result.FormattedValue, statement.TargetName));
            if (_history.Count > AppConstants.MaxHistoryEntries)
            {
                _history.RemoveAt(_history.Count - 1);
            }
        }

        return result;
    }

    /// <summary>
    /// Defines or replaces a variable.
    /// </summary>
    /// <param name="name">The variable name.</param>
    /// <param name="value">The variable value.</param>
    /// <exception cref="ExpressionException">The name is reserved or is not a valid identifier.</exception>
    public void SetVariable(string name, double value)
    {
        IReadOnlyList<Token> tokens = Lexer.Tokenize(name);
        if (tokens.Count != 2 || tokens[0].Type != TokenType.Identifier)
        {
            throw new ExpressionException(ExpressionErrorCode.UnexpectedToken, 0, name);
        }

        if (MathFunctions.IsReservedName(name))
        {
            throw new ExpressionException(ExpressionErrorCode.ReservedName, 0, name);
        }

        _variables[name] = value;
    }

    /// <summary>
    /// Removes a variable.
    /// </summary>
    /// <param name="name">The variable name.</param>
    /// <returns><see langword="true"/> if the variable existed.</returns>
    public bool RemoveVariable(string name) => _variables.Remove(name);

    /// <summary>
    /// Removes every user variable and resets <c>ans</c> to 0.
    /// </summary>
    public void ClearVariables()
    {
        _variables.Clear();
        Answer = 0;
    }

    /// <summary>
    /// Removes every history entry.
    /// </summary>
    public void ClearHistory() => _history.Clear();

    /// <summary>
    /// Returns a copy of the variables visible to expressions, including <c>ans</c>.
    /// </summary>
    public IReadOnlyDictionary<string, double> GetVariablesSnapshot()
        => new Dictionary<string, double>(_variables, StringComparer.Ordinal)
        {
            [AppConstants.AnswerVariableName] = Answer,
        };

    /// <summary>
    /// Builds the evaluation context of the calculator (strict mode, no free variable).
    /// </summary>
    private EvaluationContext CreateContext() => new(AngleUnit, GetVariablesSnapshot(), ParameterName: null, Strict: true);
}

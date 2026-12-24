using System.Globalization;
using DevToys.Api;
using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Parsing;
using ScientificTools.Models;
using ScientificTools.Resources;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;
using ScientificTools.Utils.Logging;
using static DevToys.Api.GUI;

namespace ScientificTools.UI.ScientificCalculator;

/// <summary>
/// Evaluator pane: expression input with live result, keypad, history and variables.
/// </summary>
internal sealed partial class ScientificCalculatorGuiTool
{
    /// <summary>Keys of the "functions" group of the keypad: (label, inserted text).</summary>
    private static readonly (string Label, string Text)[] FunctionKeys =
    [
        ("sin", "sin("), ("cos", "cos("), ("tan", "tan("), ("asin", "asin("), ("acos", "acos("), ("atan", "atan("),
        ("atan2", "atan2("), ("sinh", "sinh("), ("cosh", "cosh("), ("tanh", "tanh("), ("ln", "ln("), ("log2", "log2("),
        ("log10", "log10("), ("exp", "exp("), ("√", "sqrt("), ("∛", "cbrt("), ("abs", "abs("), ("floor", "floor("),
        ("ceil", "ceil("), ("round", "round("), ("min", "min("), ("max", "max("), ("gcd", "gcd("), ("lcm", "lcm("),
    ];

    /// <summary>Keys of the "operators" group of the keypad.</summary>
    private static readonly (string Label, string Text)[] OperatorKeys =
    [
        ("+", " + "), ("−", " - "), ("×", " * "), ("÷", " / "), ("^", "^"), ("%", " % "), ("!", "!"), ("(", "("),
        (")", ")"), (",", ", "), ("&", " & "), ("|", " | "), ("xor", " xor "), ("~", "~"), ("<<", " << "), (">>", " >> "),
        ("0x", "0x"), ("0b", "0b"),
    ];

    /// <summary>Keys of the "constants" group of the keypad.</summary>
    private static readonly (string Label, string Text)[] ConstantKeys =
    [
        ("π", "pi"), ("e", "e"), ("φ", "phi"), ("τ", "tau"), ("ans", "ans"), ("x", "x"), ("=", " = "),
    ];

    private readonly IUISingleLineTextInput _expressionInput = SingleLineTextInput();
    private readonly IUILabel _resultLabel = Label();
    private readonly IUILabel _resultDetailsLabel = Label();
    private readonly IUIInfoBar _calculatorErrorBar = InfoBar();
    private readonly IUIDataGrid _historyGrid = DataGrid();
    private readonly IUIDataGrid _variablesGrid = DataGrid();

    private string _lastFormattedResult = string.Empty;
    private bool _suppressInputHandler;

    /// <summary>
    /// Builds the evaluator pane.
    /// </summary>
    private IUIElement BuildCalculatorPane()
    {
        _expressionInput
            .Title(Strings.ExpressionTitle)
            .OnTextChanged(OnExpressionChanged);

        _resultLabel.Style(UILabelStyle.Subtitle).NeverWrap();
        _resultDetailsLabel.Style(UILabelStyle.Caption).WrapIfNeeded();
        _calculatorErrorBar.Error().NonClosable().ShowIcon().Close();

        IUIElement actions = Wrap()
            .SmallSpacing()
            .WithChildren(
                Button().AccentAppearance().Icon(AppConstants.IconFontName, AppConstants.Icons.Equal).Text(Strings.EvaluateButton).OnClick(CommitExpressionAsync),
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.Backspace).Text(Strings.BackspaceButton).OnClick(DeleteLastCharacter),
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.Dismiss).Text(Strings.ClearButton).OnClick(() => SetExpression(string.Empty)),
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.Copy).Text(Strings.CopyResultButton).OnClick(() => CopyToClipboardAsync(_lastFormattedResult)));

        IUIElement input = Stack()
            .Vertical()
            .MediumSpacing()
            .WithChildren(
                Setting()
                    .Icon(AppConstants.IconFontName, AppConstants.Icons.Calculator)
                    .Title(Strings.AngleUnitTitle)
                    .Description(Strings.AngleUnitDescription)
                    .Handle(
                        _settingsProvider,
                        SharedSettings.AngleUnit,
                        OnAngleUnitChanged,
                        Item(Strings.AngleUnitRadians, AngleUnit.Radians),
                        Item(Strings.AngleUnitDegrees, AngleUnit.Degrees)),
                _expressionInput,
                Card(
                    Stack()
                        .Vertical()
                        .SmallSpacing()
                        .WithChildren(_resultLabel, _resultDetailsLabel)),
                _calculatorErrorBar,
                actions,
                BuildKeypad());

        _historyGrid
            .Title(Strings.HistoryTitle)
            .WithColumns(Strings.HistoryColumnExpression, Strings.HistoryColumnResult, string.Empty)
            .AllowSelectItem()
            .Extendable()
            .OnRowSelected(OnHistoryRowSelected)
            .CommandBarExtraContent(
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.Delete).Text(Strings.ClearHistoryButton).OnClick(ClearHistory));

        _variablesGrid
            .Title(Strings.VariablesTitle)
            .WithColumns(Strings.VariablesColumnName, Strings.VariablesColumnValue, string.Empty)
            .ForbidSelectItem()
            .CommandBarExtraContent(
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.Delete).Text(Strings.ClearVariablesButton).OnClick(ClearVariables));

        return Stack()
            .Vertical()
            .MediumSpacing()
            .WithChildren(input, _historyGrid, _variablesGrid);
    }

    /// <summary>
    /// Builds the collapsible keypad, grouped by kind of key.
    /// </summary>
    private IUIElement BuildKeypad()
    {
        IUIElement KeyGroup(string title, (string Label, string Text)[] keys)
            => Stack()
                .Vertical()
                .SmallSpacing()
                .WithChildren(
                    Label().Style(UILabelStyle.BodyStrong).Text(title),
                    Wrap()
                        .SmallSpacing()
                        .WithChildren(keys.Select(key => (IUIElement)Button().Text(key.Label).OnClick(() => InsertText(key.Text))).ToArray()));

        return SettingGroup()
            .Icon(AppConstants.IconFontName, AppConstants.Icons.Keyboard)
            .Title(Strings.KeypadTitle)
            .Description(Strings.KeypadDescription)
            .WithChildren(
                KeyGroup(Strings.KeypadFunctions, FunctionKeys),
                KeyGroup(Strings.KeypadOperators, OperatorKeys),
                KeyGroup(Strings.KeypadConstants, ConstantKeys));
    }

    /// <summary>
    /// Updates the live result while typing. An expression ending with '=' is evaluated and committed.
    /// </summary>
    private async ValueTask OnExpressionChanged(string text)
    {
        if (_suppressInputHandler)
        {
            return;
        }

        if (TryGetCommitShortcut(text, out string statement))
        {
            SetExpression(statement);
            await CommitExpressionAsync();
            return;
        }

        RefreshCalculatorPreview(text);
    }

    /// <summary>
    /// Detects the "type '=' at the end to evaluate" shortcut. A trailing '=' after a bare name
    /// (e.g. <c>rate =</c>) is the start of an assignment, not a request to evaluate.
    /// </summary>
    /// <param name="text">The text of the input.</param>
    /// <param name="statement">The statement to evaluate, without the trailing '='.</param>
    internal static bool TryGetCommitShortcut(string text, out string statement)
    {
        statement = string.Empty;
        string trimmed = text.TrimEnd();
        if (!trimmed.EndsWith('='))
        {
            return false;
        }

        statement = trimmed[..^1].TrimEnd();
        if (statement.Length == 0)
        {
            return false;
        }

        try
        {
            IReadOnlyList<Token> tokens = Lexer.Tokenize(statement);
            bool isBareName = tokens.Count == 2 && tokens[0].Type == TokenType.Identifier;
            bool isFunctionHead = tokens.Count == 5 && tokens[0].Type == TokenType.Identifier && tokens[1].Type == TokenType.LeftParen
                                  && tokens[2].Type == TokenType.Identifier && tokens[3].Type == TokenType.RightParen;
            if (isBareName || isFunctionHead)
            {
                return false;
            }

            Parser.ParseStatement(statement);
            return true;
        }
        catch (ExpressionException)
        {
            return false;
        }
    }

    /// <summary>
    /// Shows the result of the current expression without committing it.
    /// </summary>
    private void RefreshCalculatorPreview(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            _calculatorErrorBar.Close();
            ShowResult(Calculator.Answer, null, $"{Strings.ResultPlaceholder} {Strings.EvaluateHint}");
            return;
        }

        try
        {
            CalculationResult result = Calculator.Evaluate(text, commit: false);
            _calculatorErrorBar.Close();
            ShowResult(result.Value, result.AssignedVariable, null);
        }
        catch (Exception ex) when (ex is ExpressionException or ArithmeticException or OverflowException)
        {
            _logger.LogEvaluationFailed(ex.Message);
            _calculatorErrorBar.Description(ErrorMessageFormatter.Format(ex)).Open();
        }
    }

    /// <summary>
    /// Evaluates the current expression, adds it to the history and updates <c>ans</c> and variables.
    /// </summary>
    private ValueTask CommitExpressionAsync()
    {
        string text = _expressionInput.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            return ValueTask.CompletedTask;
        }

        try
        {
            CalculationResult result = Calculator.Evaluate(text, commit: true);
            _calculatorErrorBar.Close();
            SetExpression(string.Empty);
            ShowResult(result.Value, result.AssignedVariable, text.Trim());
            RefreshHistory();
            RefreshVariables();

            // Curves of the graphing calculator may use the variables.
            _session.NotifyChanged(this);
        }
        catch (Exception ex) when (ex is ExpressionException or ArithmeticException or OverflowException)
        {
            _logger.LogEvaluationFailed(ex.Message);
            _calculatorErrorBar.Description(ErrorMessageFormatter.Format(ex)).Open();
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Displays a value, its representation in other bases for integers, and an optional caption.
    /// </summary>
    private void ShowResult(double value, string? assignedVariable, string? caption)
    {
        string formatted = NumberFormatter.Format(value);
        _lastFormattedResult = formatted;
        _resultLabel.Text(assignedVariable is null ? $"= {formatted}" : $"{assignedVariable} = {formatted}");

        var details = new List<string>();
        if (!string.IsNullOrEmpty(caption))
        {
            details.Add(caption);
        }

        if (NumberFormatter.IsDisplayableInteger(value))
        {
            details.Add(string.Format(
                CultureInfo.CurrentCulture,
                Strings.OtherBasesFormat,
                NumberFormatter.ToHexadecimal(value),
                NumberFormatter.ToBinary(value),
                NumberFormatter.ToOctal(value)));
        }

        _resultDetailsLabel.Text(string.Join(Environment.NewLine, details));
    }

    /// <summary>
    /// Appends a keypad text to the expression.
    /// </summary>
    private void InsertText(string text) => _expressionInput.Text(_expressionInput.Text + text);

    /// <summary>
    /// Removes the last character of the expression.
    /// </summary>
    private void DeleteLastCharacter()
    {
        string text = _expressionInput.Text;
        if (text.Length > 0)
        {
            _expressionInput.Text(text[..^1]);
        }
    }

    /// <summary>
    /// Replaces the expression, refreshing the preview once.
    /// </summary>
    private void SetExpression(string text)
    {
        _suppressInputHandler = true;
        try
        {
            _expressionInput.Text(text);
        }
        finally
        {
            _suppressInputHandler = false;
        }

        RefreshCalculatorPreview(text);
    }

    /// <summary>
    /// Applies a new angle unit to the calculator and the graph.
    /// </summary>
    private void OnAngleUnitChanged(AngleUnit unit)
    {
        Calculator.AngleUnit = unit;
        RefreshCalculatorPreview(_expressionInput.Text);
        _session.NotifyChanged(this);
    }

    /// <summary>
    /// Puts a history entry back into the expression input.
    /// </summary>
    private void OnHistoryRowSelected(IUIDataGridRow? row)
    {
        if (row?.Value is HistoryEntry entry)
        {
            SetExpression(entry.Input);
        }
    }

    /// <summary>
    /// Rebuilds the history grid (most recent first), each row with a copy button.
    /// </summary>
    private void RefreshHistory()
    {
        IUIDataGridRow[] rows = Calculator.History
            .Select(entry => Row(
                entry,
                Cell(entry.Input),
                Cell(entry.FormattedValue),
                Cell(Button()
                    .Icon(AppConstants.IconFontName, AppConstants.Icons.Copy)
                    .Text(Strings.CopyButton)
                    .OnClick(() => CopyToClipboardAsync(entry.FormattedValue)))))
            .ToArray();
        _historyGrid.WithRows(rows);
    }

    /// <summary>
    /// Rebuilds the variables grid: <c>ans</c> first, then user variables sorted by name.
    /// </summary>
    private void RefreshVariables()
    {
        var rows = new List<IUIDataGridRow>
        {
            Row(
                AppConstants.AnswerVariableName,
                Cell(AppConstants.AnswerVariableName),
                Cell(NumberFormatter.Format(Calculator.Answer)),
                Cell(Button()
                    .Icon(AppConstants.IconFontName, AppConstants.Icons.Copy)
                    .Text(Strings.CopyButton)
                    .OnClick(() => CopyToClipboardAsync(NumberFormatter.Format(Calculator.Answer))))),
        };

        foreach (KeyValuePair<string, double> variable in Calculator.Variables.OrderBy(v => v.Key, StringComparer.Ordinal))
        {
            string name = variable.Key;
            rows.Add(Row(
                name,
                Cell(name),
                Cell(NumberFormatter.Format(variable.Value)),
                Cell(Button()
                    .Icon(AppConstants.IconFontName, AppConstants.Icons.Delete)
                    .Text(Strings.RemoveButton)
                    .OnClick(() => RemoveVariable(name)))));
        }

        _variablesGrid.WithRows(rows.ToArray());
    }

    /// <summary>
    /// Removes a user variable.
    /// </summary>
    private void RemoveVariable(string name)
    {
        Calculator.RemoveVariable(name);
        RefreshVariables();
        RefreshCalculatorPreview(_expressionInput.Text);
        _session.NotifyChanged(this);
    }

    /// <summary>
    /// Clears the history.
    /// </summary>
    private void ClearHistory()
    {
        Calculator.ClearHistory();
        RefreshHistory();
    }

    /// <summary>
    /// Clears every variable and resets <c>ans</c>.
    /// </summary>
    private void ClearVariables()
    {
        Calculator.ClearVariables();
        RefreshVariables();
        RefreshCalculatorPreview(_expressionInput.Text);
        _session.NotifyChanged(this);
    }
}

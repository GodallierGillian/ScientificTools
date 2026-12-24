using System.Globalization;
using DevToys.Api;
using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Parsing;
using ScientificTools.Models;
using ScientificTools.Resources;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;
using ScientificTools.Utils.Logging;
using ScientificTools.UI.ScientificCalculator.Keypad;
using static DevToys.Api.GUI;

namespace ScientificTools.UI.ScientificCalculator;

/// <summary>
/// Evaluator pane: expression input with live result, keypad, history and variables.
/// </summary>
internal sealed partial class ScientificCalculatorGuiTool
{
    /// <summary>Functions missing from the standard keypad: (label, inserted text).</summary>
    private static readonly (string Label, string Text)[] FunctionKeys =
    [
        ("sinh", "sinh("), ("cosh", "cosh("), ("tanh", "tanh("), ("atan2", "atan2("), ("log2", "log2("), ("∛", "cbrt("),
        ("abs", "abs("), ("floor", "floor("), ("ceil", "ceil("), ("round", "round("), ("min", "min("), ("max", "max("),
        ("gcd", "gcd("), ("lcm", "lcm("), (",", ", "), ("φ", "phi"), ("τ", "tau"), ("=", " = "),
    ];

    /// <summary>Integer and bitwise operators.</summary>
    private static readonly (string Label, string Text)[] ProgrammerKeys =
    [
        ("0x", "0x"), ("0b", "0b"), ("0o", "0o"), ("mod", " % "), ("&", " & "), ("|", " | "), ("xor", " xor "), ("~", "~"),
        ("<<", " << "), (">>", " >> "),
    ];

    private readonly IUISingleLineTextInput _expressionInput = SingleLineTextInput("sc-expression");
    private readonly IUILabel _resultLabel = Label("sc-result");
    private readonly IUILabel _resultDetailsLabel = Label("sc-result-details");
    private readonly IUIInfoBar _calculatorErrorBar = InfoBar("sc-error");
    private readonly IUIWebView _keypadView = WebView("sc-keypad");
    private readonly IUIDataGrid _historyGrid = DataGrid("sc-history");
    private readonly IUIDataGrid _variablesGrid = DataGrid("sc-variables");

    private AngleUnitSelector _angleUnitSelector = null!;
    private double _lastValue;
    private string? _lastAssignedVariable;
    private string? _lastCaption;
    private bool _showFraction;
    private string _lastFormattedResult = string.Empty;
    private bool _suppressInputHandler;

    /// <summary>Position in the history while browsing it with the arrows; -1 when not browsing.</summary>
    private int _historyIndex = -1;

    /// <summary>Rows of the main grid.</summary>
    private enum MainRow
    {
        Content,
    }

    /// <summary>Columns of the main grid.</summary>
    private enum MainColumn
    {
        Calculator,
        Memory,
    }

    /// <summary>
    /// Builds the two columns: the calculator on the left; its settings, history and variables on the right.
    /// </summary>
    private IUIElement BuildCalculatorPane()
    {
        _expressionInput
            .Title(Strings.ExpressionTitle)
            .OnTextChanged(OnExpressionChanged);

        _resultLabel.Style(UILabelStyle.Subtitle).NeverWrap();
        _resultDetailsLabel.Style(UILabelStyle.Caption).WrapIfNeeded();
        _calculatorErrorBar.Error().NonClosable().ShowIcon().Close();
        _angleUnitSelector = new AngleUnitSelector("sc", _settingsProvider, OnAngleUnitChanged);

        // The keypad clicks these buttons: see HOST_BUTTONS in keypad.js.
        IUIElement actions = Wrap()
            .SmallSpacing()
            .WithChildren(
                Button("sc-evaluate").AccentAppearance().Icon(AppConstants.IconFontName, AppConstants.Icons.Equal).Text(Strings.EvaluateButton).OnClick(CommitExpressionAsync),
                Button("sc-clear").Icon(AppConstants.IconFontName, AppConstants.Icons.Dismiss).Text(Strings.ClearButton).OnClick(ClearExpression),
                Button("sc-copy").Icon(AppConstants.IconFontName, AppConstants.Icons.Copy).Text(Strings.CopyResultButton).OnClick(() => CopyToClipboardAsync(_lastFormattedResult)),
                Button("sc-fraction").Text(Strings.FractionButton).OnClick(ToggleFraction),
                Button("sc-previous").Icon(AppConstants.IconFontName, AppConstants.Icons.ArrowUp).OnClick(() => BrowseHistory(1)),
                Button("sc-next").Icon(AppConstants.IconFontName, AppConstants.Icons.ArrowDown).OnClick(() => BrowseHistory(-1)));

        IUIElement calculator = Stack()
            .Vertical()
            .MediumSpacing()
            .WithChildren(
                _expressionInput,
                Card(
                    Stack()
                        .Vertical()
                        .SmallSpacing()
                        .WithChildren(_resultLabel, _resultDetailsLabel)),
                _calculatorErrorBar,
                actions,
                _keypadView,
                BuildMoreKeys());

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

        IUIElement memory = Stack()
            .Vertical()
            .MediumSpacing()
            .WithChildren(
                Setting("sc-keypad-style")
                    .Icon(AppConstants.IconFontName, AppConstants.Icons.Keyboard)
                    .Title(Strings.KeypadTitle)
                    .Description(Strings.KeypadDescription)
                    .Handle(
                        _settingsProvider,
                        SharedSettings.KeypadStyle,
                        _ => RenderKeypad(),
                        Item(Strings.KeypadStandard, KeypadStyle.Standard),
                        Item("Casio", KeypadStyle.Casio),
                        Item("Texas Instruments", KeypadStyle.TexasInstruments)),
                _angleUnitSelector.Element.Icon(AppConstants.IconFontName, AppConstants.Icons.Calculator),
                _historyGrid,
                _variablesGrid);

        RenderKeypad();

        return Grid()
            .ColumnLargeSpacing()
            .Rows((MainRow.Content, Auto))
            .Columns(
                (MainColumn.Calculator, new UIGridLength(1, UIGridUnitType.Fraction)),
                (MainColumn.Memory, new UIGridLength(1, UIGridUnitType.Fraction)))
            .Cells(
                Cell(MainRow.Content, MainColumn.Calculator, calculator),
                Cell(MainRow.Content, MainColumn.Memory, memory));
    }

    /// <summary>
    /// Builds the collapsible list of the keys which have no place on the standard keypad.
    /// </summary>
    private IUIElement BuildMoreKeys()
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

        return SettingGroup("sc-more-keys")
            .Icon(AppConstants.IconFontName, AppConstants.Icons.Add)
            .Title(Strings.MoreKeysTitle)
            .Description(Strings.MoreKeysDescription)
            .WithChildren(
                KeyGroup(Strings.KeypadFunctions, FunctionKeys),
                KeyGroup(Strings.KeypadProgrammer, ProgrammerKeys));
    }

    /// <summary>
    /// Draws the keypad of the selected calculator.
    /// </summary>
    private void RenderKeypad()
        => _keypadView.RenderHTML(KeypadHtmlBuilder.Build(
            _settingsProvider.GetSetting(SharedSettings.KeypadStyle),
            _angleUnitSelector.Current,
            darkTheme: _themeListener.ActualAppTheme == ApplicationTheme.Dark));

    /// <summary>
    /// Updates the live result while typing. An expression ending with '=' is evaluated and committed.
    /// </summary>
    private async ValueTask OnExpressionChanged(string text)
    {
        if (_suppressInputHandler)
        {
            return;
        }

        _historyIndex = -1;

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
            ShowResult(Calculator.Answer, null, Strings.EvaluateHint);
            return;
        }

        try
        {
            CalculationResult result = Calculator.Evaluate(CloseParentheses(text), commit: false);
            _calculatorErrorBar.Close();
            ShowResult(result.Value, result.AssignedVariable, null);
        }
        catch (ExpressionException ex) when (ex.Code == ExpressionErrorCode.UnexpectedEnd)
        {
            // Still being typed, e.g. "2 + " or "sin(": an error would flash at almost every key.
            _calculatorErrorBar.Close();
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
        string text = CloseParentheses(_expressionInput.Text);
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
    /// Adds the closing parentheses missing at the end of an expression, as calculators do: <c>sin(90</c> gives <c>sin(90)</c>.
    /// </summary>
    /// <param name="text">The typed expression.</param>
    internal static string CloseParentheses(string text)
    {
        int open = 0;
        foreach (char c in text)
        {
            open += c switch { '(' => 1, ')' => -1, _ => 0 };
        }

        return open > 0 ? text + new string(')', open) : text;
    }

    /// <summary>
    /// Displays a value, its representation in other bases for integers, and an optional caption.
    /// </summary>
    private void ShowResult(double value, string? assignedVariable, string? caption)
    {
        (_lastValue, _lastAssignedVariable, _lastCaption) = (value, assignedVariable, caption);
        string formatted = (_showFraction ? FractionFormatter.TryFormat(value) : null) ?? NumberFormatter.Format(value);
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
    /// Switches between the decimal and the fraction display of the results.
    /// </summary>
    private void ToggleFraction()
    {
        _showFraction = !_showFraction;
        ShowResult(_lastValue, _lastAssignedVariable, _lastCaption);
    }

    /// <summary>
    /// Puts an older (1) or a more recent (-1) expression of the history back into the input.
    /// </summary>
    private void BrowseHistory(int offset)
    {
        int index = Math.Clamp(_historyIndex + offset, -1, Calculator.History.Count - 1);
        if (index != _historyIndex)
        {
            SetExpression(index < 0 ? string.Empty : Calculator.History[index].Input);
            _historyIndex = index;
        }
    }

    /// <summary>
    /// Appends the text of a key to the expression.
    /// </summary>
    private void InsertText(string text) => _expressionInput.Text(_expressionInput.Text + text);

    /// <summary>
    /// Empties the expression.
    /// </summary>
    private void ClearExpression() => SetExpression(string.Empty);

    /// <summary>
    /// Replaces the expression, refreshing the preview once.
    /// </summary>
    private void SetExpression(string text)
    {
        _historyIndex = -1;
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
        RenderKeypad();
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

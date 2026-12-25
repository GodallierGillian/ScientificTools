using System.ComponentModel.Composition;
using DevToys.Api;
using Microsoft.Extensions.Logging;
using ScientificTools.Core;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Resources;
using ScientificTools.UI.Shared;
using ScientificTools.Utils.Constants;
using static DevToys.Api.GUI;

namespace ScientificTools.UI.ScientificCalculator;

/// <summary>
/// Scientific and programmer calculator: expression, keypad, history and variables.
/// </summary>
/// <remarks>
/// The variables, <c>ans</c> and the angle unit are shared with the graphing calculator through <see cref="CalculatorSession"/>.
/// The evaluator itself lives in the <c>.Calculator.cs</c> partial file.
/// </remarks>
[Export(typeof(IGuiTool))]
[Name(AppConstants.ToolInternalName)]
[ToolDisplayInformation(
    IconFontName = AppConstants.IconFontName,
    IconGlyph = AppConstants.Icons.Calculator,
    GroupName = AppConstants.ToolGroupName,
    ResourceManagerAssemblyIdentifier = nameof(ScientificToolsResourceAssemblyIdentifier),
    ResourceManagerBaseName = AppConstants.ResourceManagerBaseName,
    ShortDisplayTitleResourceName = nameof(Strings.ShortDisplayTitle),
    LongDisplayTitleResourceName = nameof(Strings.LongDisplayTitle),
    DescriptionResourceName = nameof(Strings.Description),
    AccessibleNameResourceName = nameof(Strings.AccessibleName),
    SearchKeywordsResourceName = nameof(Strings.SearchKeywords))]
[AcceptedDataTypeName(AppConstants.MathExpressionDataTypeName)]
internal sealed partial class ScientificCalculatorGuiTool : IGuiTool, IDisposable
{
    private readonly ISettingsProvider _settingsProvider;
    private readonly IClipboard _clipboard;
    private readonly IThemeListener _themeListener;
    private readonly CalculatorSession _session;
    private readonly ILogger _logger;

    private UIToolView? _view;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScientificCalculatorGuiTool"/> class. Called by DevToys (MEF).
    /// </summary>
    /// <param name="settingsProvider">Persists the tool settings.</param>
    /// <param name="clipboard">Gives access to the clipboard (copy buttons).</param>
    /// <param name="themeListener">Tells whether DevToys uses the light or the dark theme (keypad).</param>
    /// <param name="session">The calculator session shared with the graphing calculator.</param>
    [ImportingConstructor]
    public ScientificCalculatorGuiTool(
        ISettingsProvider settingsProvider,
        IClipboard clipboard,
        IThemeListener themeListener,
        CalculatorSession session)
    {
        _settingsProvider = settingsProvider;
        _clipboard = clipboard;
        _themeListener = themeListener;
        _session = session;
        _logger = this.Log();

        Calculator.AngleUnit = _settingsProvider.GetSetting(SharedSettings.AngleUnit);
        _themeListener.ThemeChanged += OnThemeChanged;
        _session.Changed += OnSessionChanged;
    }

    /// <summary>
    /// Gets the view of the tool, built on first access.
    /// </summary>
    public UIToolView View => _view ??= BuildView();

    /// <summary>
    /// Gets the shared calculator.
    /// </summary>
    private CalculatorService Calculator => _session.Calculator;

    /// <summary>
    /// Receives an expression detected in the clipboard by <c>MathExpressionDataTypeDetector</c>.
    /// </summary>
    /// <param name="dataTypeName">The detected data type.</param>
    /// <param name="parsedData">The expression text.</param>
    public void OnDataReceived(string dataTypeName, object? parsedData)
    {
        if (dataTypeName == AppConstants.MathExpressionDataTypeName && parsedData is string expression)
        {
            _ = View; // Makes sure the controls exist.
            _expressionInput.Text(expression);
        }
    }

    /// <summary>
    /// Releases event subscriptions.
    /// </summary>
    public void Dispose()
    {
        _themeListener.ThemeChanged -= OnThemeChanged;
        _session.Changed -= OnSessionChanged;
    }

    /// <summary>
    /// Redraws the keypad with the colors of the new theme.
    /// </summary>
    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (_view is not null)
        {
            _keypad.Render();
        }
    }

    /// <summary>
    /// Builds the view. It scrolls, so that the expanded keypad never hides the history and the variables.
    /// </summary>
    private UIToolView BuildView()
    {
        var view = new UIToolView(isScrollable: true, BuildCalculatorPane());
        RefreshCalculatorPreview(string.Empty);
        RefreshVariables();
        return view;
    }

    /// <summary>
    /// Reflects a change made by the graphing calculator (angle unit).
    /// </summary>
    private void OnSessionChanged(object? sender, EventArgs e)
    {
        if (ReferenceEquals(sender, this) || _view is null)
        {
            return;
        }

        _angleUnitSelector.Refresh();
        _keypad.Render();
        RefreshCalculatorPreview(_expressionInput.Text);
        RefreshVariables();
    }

    /// <summary>
    /// Copies a text to the clipboard.
    /// </summary>
    private ValueTask CopyToClipboardAsync(string text) => new(_clipboard.SetClipboardTextAsync(text));
}

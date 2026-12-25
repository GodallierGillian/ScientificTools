using System.ComponentModel.Composition;
using DevToys.Api;
using Microsoft.Extensions.Logging;
using ScientificTools.Core;
using ScientificTools.Data;
using ScientificTools.Data.Interfaces;
using ScientificTools.Resources;
using ScientificTools.UI.Shared;
using ScientificTools.Utils.Constants;
using static DevToys.Api.GUI;

namespace ScientificTools.UI.GraphingCalculator;

/// <summary>
/// Graphing calculator: curve definitions and view settings on the left, interactive graph on the right.
/// </summary>
/// <remarks>
/// Curves can use the variables of the scientific calculator, shared through <see cref="CalculatorSession"/>.
/// The plotter itself lives in the <c>.Plot.cs</c> partial file.
/// </remarks>
[Export(typeof(IGuiTool))]
[Name(AppConstants.GraphToolInternalName)]
[ToolDisplayInformation(
    IconFontName = AppConstants.IconFontName,
    IconGlyph = AppConstants.Icons.Chart,
    GroupName = AppConstants.ToolGroupName,
    ResourceManagerAssemblyIdentifier = nameof(ScientificToolsResourceAssemblyIdentifier),
    ResourceManagerBaseName = AppConstants.ResourceManagerBaseName,
    ShortDisplayTitleResourceName = nameof(Strings.GraphShortDisplayTitle),
    LongDisplayTitleResourceName = nameof(Strings.GraphLongDisplayTitle),
    DescriptionResourceName = nameof(Strings.GraphDescription),
    AccessibleNameResourceName = nameof(Strings.GraphAccessibleName),
    SearchKeywordsResourceName = nameof(Strings.GraphSearchKeywords))]
internal sealed partial class GraphingCalculatorGuiTool : IGuiTool, IDisposable
{
    private readonly ISettingsProvider _settingsProvider;
    private readonly IThemeListener _themeListener;
    private readonly IFileStorageService _fileStorageService;
    private readonly CalculatorSession _session;
    private readonly ILogger _logger;

    private UIToolView? _view;

    /// <summary>
    /// Initializes a new instance of the <see cref="GraphingCalculatorGuiTool"/> class. Called by DevToys (MEF).
    /// </summary>
    /// <param name="settingsProvider">Persists the tool settings.</param>
    /// <param name="fileStorage">Opens the save dialog (graph export).</param>
    /// <param name="themeListener">Tells whether DevToys uses the light or the dark theme.</param>
    /// <param name="session">The calculator session shared with the scientific calculator.</param>
    [ImportingConstructor]
    public GraphingCalculatorGuiTool(
        ISettingsProvider settingsProvider,
        IFileStorage fileStorage,
        IThemeListener themeListener,
        CalculatorSession session)
    {
        _settingsProvider = settingsProvider;
        _themeListener = themeListener;
        _fileStorageService = new LocalFileStorageService(fileStorage);
        _session = session;
        _logger = this.Log();

        _session.Calculator.AngleUnit = _settingsProvider.GetSetting(SharedSettings.AngleUnit);
        _themeListener.ThemeChanged += OnThemeChanged;
        _session.Changed += OnSessionChanged;
    }

    /// <summary>
    /// Gets the view of the tool, built on first access.
    /// </summary>
    public UIToolView View => _view ??= BuildView();

    /// <summary>
    /// The graphing calculator accepts no data from the smart detection.
    /// </summary>
    /// <param name="dataTypeName">The detected data type.</param>
    /// <param name="parsedData">The detected data.</param>
    public void OnDataReceived(string dataTypeName, object? parsedData)
    {
    }

    /// <summary>
    /// Releases event subscriptions and pending work.
    /// </summary>
    public void Dispose()
    {
        _themeListener.ThemeChanged -= OnThemeChanged;
        _session.Changed -= OnSessionChanged;
        _graphUpdateCancellation?.Cancel();
        _graphUpdateCancellation?.Dispose();
    }

    /// <summary>
    /// Builds the view: settings on the left, graph on the right, both fitted to the window.
    /// </summary>
    private UIToolView BuildView()
    {
        var view = new UIToolView(isScrollable: false, BuildGraphPane());
        RequestGraphUpdate(immediate: true);
        return view;
    }

    /// <summary>
    /// Re-renders the graph with the colors of the new theme.
    /// </summary>
    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (_view is not null)
        {
            UpdateKeypad();
            RequestGraphUpdate(immediate: true);
        }
    }

    /// <summary>
    /// Re-renders the graph when the scientific calculator changed the variables or the angle unit.
    /// </summary>
    private void OnSessionChanged(object? sender, EventArgs e)
    {
        if (!ReferenceEquals(sender, this) && _view is not null)
        {
            _angleUnitSelector.Refresh();
            RequestGraphUpdate(immediate: false);
        }
    }
}

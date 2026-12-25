using System.Diagnostics;
using System.Globalization;
using DevToys.Api;
using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Graphing;
using ScientificTools.Core.Graphing.Analysis;
using ScientificTools.Core.Graphing.Compilation;
using ScientificTools.Core.Graphing.Export;
using ScientificTools.Core.Graphing.Rendering;
using ScientificTools.Core.Parsing;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Models.Graphing;
using ScientificTools.Resources;
using ScientificTools.UI.Keypad;
using ScientificTools.UI.Shared;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;
using ScientificTools.Utils.Formatting;
using ScientificTools.Utils.Logging;
using static DevToys.Api.GUI;

namespace ScientificTools.UI.GraphingCalculator;

/// <summary>
/// Plotter: curve definitions, view bounds, interactive graph, remarkable points and export.
/// </summary>
internal sealed partial class GraphingCalculatorGuiTool
{
    /// <summary>Delay between the last keystroke and the graph refresh.</summary>
    private static readonly TimeSpan GraphUpdateDelay = TimeSpan.FromMilliseconds(300);

    /// <summary>Curves shown when the tool opens, as examples.</summary>
    private static readonly string[] InitialFunctions = ["f(x) = x * log2(x)", "g(x) = x^2"];

    private readonly List<PlotSlot> _slots = [];
    private readonly IUIStack _slotsStack = Stack();
    private readonly IUIButton _addFunctionButton = Button("gc-add");
    private readonly IUIButton _keypadButton = Button("gc-keypad-toggle");
    private readonly IUIInfoBar _graphErrorBar = InfoBar();
    private readonly IUIInfoBar _exportInfoBar = InfoBar();
    private readonly IUIWebView _graphView = WebView("gc-graph");
    private readonly IUIDataGrid _pointsGrid = DataGrid("gc-points");
    private readonly IUINumberInput _xMinInput = NumberInput();
    private readonly IUINumberInput _xMaxInput = NumberInput();
    private readonly IUINumberInput _yMinInput = NumberInput();
    private readonly IUINumberInput _yMaxInput = NumberInput();

    private AngleUnitSelector _angleUnitSelector = null!;
    private KeypadPanel _keypad = null!;
    private Viewport _viewport = Viewport.Default;
    private bool _suppressBoundsHandler;
    private CancellationTokenSource? _graphUpdateCancellation;

    /// <summary>Rows of the settings pane.</summary>
    private enum SettingsRow
    {
        Controls,
        Points,
    }

    /// <summary>Rows of the graph pane.</summary>
    private enum GraphRow
    {
        Graph,
        Keypad,
    }

    /// <summary>Single column of a pane.</summary>
    private enum PaneColumn
    {
        Stretch,
    }

    /// <summary>
    /// Builds the two panes: settings and remarkable points on the left, graph on the right.
    /// </summary>
    private IUIElement BuildGraphPane()
    {
        for (int i = 0; i < AppConstants.MaxPlotFunctions; i++)
        {
            string initial = i < InitialFunctions.Length ? InitialFunctions[i] : string.Empty;
            _slots.Add(CreateSlot(i, initial, isShown: i < InitialFunctions.Length));
        }

        _slotsStack.Vertical().SmallSpacing().WithChildren(_slots.Select(s => s.Container).ToArray());
        _addFunctionButton
            .Icon(AppConstants.IconFontName, AppConstants.Icons.Add)
            .Text(Strings.AddFunctionButton)
            .OnClick(ShowNextSlot);
        _graphErrorBar.Error().NonClosable().ShowIcon().Close();
        _exportInfoBar.Closable().ShowIcon().Close();

        IUIElement functions = SettingGroup()
            .Icon(AppConstants.IconFontName, AppConstants.Icons.Chart)
            .Title(Strings.FunctionsTitle)
            .Description(Strings.FunctionsDescription)
            .WithChildren(_slotsStack, _addFunctionButton);

        IUIElement controls = Stack()
            .Vertical()
            .MediumSpacing()
            .WithChildren(
                functions,
                _graphErrorBar,
                BuildViewSettings(),
                BuildToolbar(),
                _exportInfoBar);

        _pointsGrid
            .Title(Strings.ShowPointsTitle)
            .WithColumns(Strings.PointsColumnKind, Strings.PointsColumnFunction, Strings.PointsColumnX, Strings.PointsColumnY)
            .Extendable()
            .ForbidSelectItem();

        UpdateSlotButtons();

        IUIElement settingsPane = Grid()
            .RowMediumSpacing()
            .Rows(
                (SettingsRow.Controls, Auto),
                (SettingsRow.Points, new UIGridLength(1, UIGridUnitType.Fraction)))
            .Columns((PaneColumn.Stretch, new UIGridLength(1, UIGridUnitType.Fraction)))
            .Cells(
                Cell(SettingsRow.Controls, PaneColumn.Stretch, controls),
                Cell(SettingsRow.Points, PaneColumn.Stretch, _pointsGrid));

        _keypad = new KeypadPanel(
            "gc-keypad", KeypadTarget.Graph, _settingsProvider, _themeListener, () => KeypadLayouts.GetGraph(PlotColors.DefaultNames));
        IUIElement graphPane = Grid()
            .RowSmallSpacing()
            .Rows(
                (GraphRow.Graph, new UIGridLength(1, UIGridUnitType.Fraction)),
                (GraphRow.Keypad, Auto))
            .Columns((PaneColumn.Stretch, new UIGridLength(1, UIGridUnitType.Fraction)))
            .Cells(
                Cell(GraphRow.Graph, PaneColumn.Stretch, _graphView),
                Cell(GraphRow.Keypad, PaneColumn.Stretch, _keypad.Element));
        UpdateKeypad();

        return SplitGrid()
            .Vertical()
            .LeftPaneLength(new UIGridLength(2, UIGridUnitType.Fraction))
            .RightPaneLength(new UIGridLength(3, UIGridUnitType.Fraction))
            .WithLeftPaneChild(settingsPane)
            .WithRightPaneChild(graphPane);
    }

    /// <summary>
    /// Shows or hides the keypad below the graph.
    /// </summary>
    private void ToggleKeypad()
    {
        _settingsProvider.SetSetting(SharedSettings.ShowGraphKeypad, !_settingsProvider.GetSetting(SharedSettings.ShowGraphKeypad));
        UpdateKeypad();
    }

    /// <summary>
    /// Applies the visibility of the keypad, and draws it with the current theme.
    /// </summary>
    private void UpdateKeypad()
    {
        if (_settingsProvider.GetSetting(SharedSettings.ShowGraphKeypad))
        {
            _keypad.Element.Show();
            _keypadButton.AccentAppearance();
            _keypad.Render();
        }
        else
        {
            _keypad.Element.Hide();
            _keypadButton.NeutralAppearance();
        }
    }

    /// <summary>
    /// Builds the collapsible view settings: bounds and remarkable points toggle.
    /// </summary>
    private IUIElement BuildViewSettings()
    {
        IUINumberInput ConfigureBound(IUINumberInput input, string title, double value)
            => input
                .Title(title)
                .Minimum(-1e12)
                .Maximum(1e12)
                .Step(1)
                .Value(value)
                .OnValueChanged(_ => OnBoundsChanged());

        _angleUnitSelector = new AngleUnitSelector("gc", _settingsProvider, OnAngleUnitChanged);

        return SettingGroup("gc-view")
            .Icon(AppConstants.IconFontName, AppConstants.Icons.ZoomIn)
            .Title(Strings.ViewTitle)
            .Description(Strings.ViewDescription)
            .WithChildren(
                Wrap()
                    .MediumSpacing()
                    .WithChildren(
                        ConfigureBound(_xMinInput, Strings.XMinTitle, _viewport.XMin),
                        ConfigureBound(_xMaxInput, Strings.XMaxTitle, _viewport.XMax),
                        ConfigureBound(_yMinInput, Strings.YMinTitle, _viewport.YMin),
                        ConfigureBound(_yMaxInput, Strings.YMaxTitle, _viewport.YMax)),
                _angleUnitSelector.Element,
                Setting("gc-equal-scale")
                    .Title(Strings.EqualScaleTitle)
                    .Description(Strings.EqualScaleDescription)
                    .Handle(_settingsProvider, SharedSettings.EqualScale, _ => RequestGraphUpdate(immediate: true)),
                Setting("gc-show-points")
                    .Title(Strings.ShowPointsTitle)
                    .Description(Strings.ShowPointsDescription)
                    .Handle(_settingsProvider, SharedSettings.ShowPointsOfInterest, _ => RequestGraphUpdate(immediate: true)));
    }

    /// <summary>
    /// Builds the zoom, reset and export buttons.
    /// </summary>
    private IUIElement BuildToolbar()
        => Wrap()
            .SmallSpacing()
            .WithChildren(
                _keypadButton.Icon(AppConstants.IconFontName, AppConstants.Icons.Keyboard).Text(Strings.KeypadTitle).OnClick(ToggleKeypad),
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.ZoomIn).Text(Strings.ZoomInButton).OnClick(() => SetViewport(_viewport.Zoom(AppConstants.ZoomStep))),
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.ZoomOut).Text(Strings.ZoomOutButton).OnClick(() => SetViewport(_viewport.Zoom(1 / AppConstants.ZoomStep))),
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.Reset).Text(Strings.ResetViewButton).OnClick(() => SetViewport(Viewport.Default)),
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.Image).Text(Strings.ExportPngButton).OnClick(() => ExportAsync(ExportFormat.Png)),
                Button().Icon(AppConstants.IconFontName, AppConstants.Icons.Image).Text(Strings.ExportSvgButton).OnClick(() => ExportAsync(ExportFormat.Svg)));

    /// <summary>
    /// Creates the controls of one curve: definition input, style button, visibility switch and remove button.
    /// </summary>
    private PlotSlot CreateSlot(int index, string initialText, bool isShown)
    {
        string defaultName = PlotColors.DefaultNames[index];
        var slot = new PlotSlot(index, defaultName, PlotColors.GetColor(index));

        slot.Input
            .Title(string.Format(CultureInfo.CurrentCulture, Strings.FunctionSlotTitle, defaultName))
            .Text(initialText)
            .OnTextChanged(_ => RequestGraphUpdate(immediate: false));
        slot.StyleButton
            .Icon(AppConstants.IconFontName, AppConstants.Icons.Settings)
            .OnClick(() => OpenCurveStyleDialogAsync(slot));
        slot.VisibilitySwitch
            .OnText(Strings.ShownText)
            .OffText(Strings.HiddenText)
            .On()
            .OnToggle(_ => RequestGraphUpdate(immediate: true));
        slot.RemoveButton
            .Icon(AppConstants.IconFontName, AppConstants.Icons.Delete)
            .Text(Strings.RemoveButton)
            .OnClick(() => HideSlot(slot));

        slot.Container
            .ColumnSmallSpacing()
            .Columns(
                (SlotColumn.Input, new UIGridLength(1, UIGridUnitType.Fraction)),
                (SlotColumn.Style, Auto),
                (SlotColumn.Switch, Auto),
                (SlotColumn.Remove, Auto))
            .Rows((SlotRow.Single, Auto))
            .Cells(
                Cell(SlotRow.Single, SlotColumn.Input, slot.Input),
                Cell(SlotRow.Single, SlotColumn.Style, slot.StyleButton.AlignVertically(UIVerticalAlignment.Bottom)),
                Cell(SlotRow.Single, SlotColumn.Switch, slot.VisibilitySwitch.AlignVertically(UIVerticalAlignment.Bottom)),
                Cell(SlotRow.Single, SlotColumn.Remove, slot.RemoveButton.AlignVertically(UIVerticalAlignment.Bottom)));

        slot.IsShown = isShown;
        if (!isShown)
        {
            slot.Container.Hide();
        }

        return slot;
    }

    /// <summary>
    /// Shows the first hidden curve slot.
    /// </summary>
    private void ShowNextSlot()
    {
        PlotSlot? slot = _slots.FirstOrDefault(s => !s.IsShown);
        if (slot is null)
        {
            return;
        }

        slot.IsShown = true;
        slot.Container.Show();
        UpdateSlotButtons();
    }

    /// <summary>
    /// Clears and hides a curve slot.
    /// </summary>
    private void HideSlot(PlotSlot slot)
    {
        slot.IsShown = false;
        slot.Input.Text(string.Empty);
        slot.Container.Hide();
        UpdateSlotButtons();
        RequestGraphUpdate(immediate: true);
    }

    /// <summary>
    /// Disables "Add a function" when every slot is used.
    /// </summary>
    private void UpdateSlotButtons()
    {
        if (_slots.All(s => s.IsShown))
        {
            _addFunctionButton.Disable();
        }
        else
        {
            _addFunctionButton.Enable();
        }
    }

    /// <summary>
    /// Applies the angle unit, which is shared with the scientific calculator.
    /// </summary>
    private void OnAngleUnitChanged(AngleUnit unit)
    {
        _session.Calculator.AngleUnit = unit;
        _session.NotifyChanged(this);
        RequestGraphUpdate(immediate: true);
    }

    /// <summary>
    /// Applies the bounds typed in the number inputs.
    /// </summary>
    private void OnBoundsChanged()
    {
        if (_suppressBoundsHandler)
        {
            return;
        }

        var viewport = new Viewport(_xMinInput.Value, _xMaxInput.Value, _yMinInput.Value, _yMaxInput.Value);
        if (!viewport.IsValid)
        {
            _graphErrorBar.Description(Strings.InvalidBounds).Open();
            return;
        }

        _viewport = viewport;
        RequestGraphUpdate(immediate: false);
    }

    /// <summary>
    /// Changes the view (zoom buttons, reset) and reflects it in the number inputs.
    /// </summary>
    private void SetViewport(Viewport viewport)
    {
        if (!viewport.IsValid)
        {
            return;
        }

        _viewport = viewport;
        _suppressBoundsHandler = true;
        try
        {
            _xMinInput.Value(RoundBound(viewport.XMin));
            _xMaxInput.Value(RoundBound(viewport.XMax));
            _yMinInput.Value(RoundBound(viewport.YMin));
            _yMaxInput.Value(RoundBound(viewport.YMax));
        }
        finally
        {
            _suppressBoundsHandler = false;
        }

        RequestGraphUpdate(immediate: true);
    }

    /// <summary>
    /// Rounds a bound to 6 significant digits for display.
    /// </summary>
    private static double RoundBound(double value)
        => double.Parse(NumberFormatter.Format(value, 6), NumberStyles.Float, CultureInfo.InvariantCulture);

    /// <summary>
    /// Refreshes the graph, either now or after a short delay (debounce while typing).
    /// </summary>
    private void RequestGraphUpdate(bool immediate)
    {
        _graphUpdateCancellation?.Cancel();
        _graphUpdateCancellation?.Dispose();
        _graphUpdateCancellation = null;

        if (immediate)
        {
            UpdateGraph();
            return;
        }

        var cancellation = new CancellationTokenSource();
        _graphUpdateCancellation = cancellation;
        _ = UpdateGraphLaterAsync(cancellation.Token);
    }

    /// <summary>
    /// Waits for the debounce delay, then refreshes the graph unless a newer request arrived.
    /// </summary>
    private async Task UpdateGraphLaterAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(GraphUpdateDelay, cancellationToken);
            UpdateGraph();
        }
        catch (OperationCanceledException)
        {
            // A newer request replaced this one.
        }
        catch (Exception ex)
        {
            _logger.LogUnexpectedError(ex, nameof(UpdateGraphLaterAsync));
        }
    }

    /// <summary>
    /// Compiles the curves, renders the interactive graph and lists the remarkable points.
    /// </summary>
    private void UpdateGraph()
    {
        var stopwatch = Stopwatch.StartNew();
        IReadOnlyList<CompiledPlotFunction> functions = CompileFunctions(out IReadOnlyList<string> errors);

        if (errors.Count > 0)
        {
            _graphErrorBar.Description(string.Join(Environment.NewLine, errors)).Open();
        }
        else if (_viewport.IsValid)
        {
            _graphErrorBar.Close();
        }

        bool showPoints = _settingsProvider.GetSetting(SharedSettings.ShowPointsOfInterest);
        PlotTheme theme = _themeListener.ActualAppTheme == ApplicationTheme.Dark ? PlotTheme.Dark : PlotTheme.Light;
        IReadOnlyList<PointOfInterest> points = showPoints ? FunctionAnalyzer.Analyze(functions, _viewport) : [];

        // Static image shown by the page until its interactive plot starts, and instead of it if scripts cannot run.
        bool equalScale = UsesEqualScale(functions);
        Viewport fallbackViewport = GetImageViewport(equalScale);
        var scene = new PlotScene(functions, points, fallbackViewport, theme, PointOfInterestFormatter.DescribePoint);
        string fallbackSvg = GraphExportService.RenderSvg(scene, AppConstants.ExportWidth, AppConstants.ExportHeight);

        _graphView.RenderHTML(GraphHtmlBuilder.Build(
            functions, _viewport, theme, _session.Calculator.AngleUnit, showPoints, CreatePlotterTexts(), fallbackSvg, equalScale));
        RefreshPoints(points);

        _logger.LogDuration(nameof(UpdateGraph), stopwatch.ElapsedMilliseconds);
    }

    /// <summary>
    /// Compiles the curves typed in the shown slots. Invalid ones are skipped and reported in <paramref name="errors"/>.
    /// </summary>
    private IReadOnlyList<CompiledPlotFunction> CompileFunctions(out IReadOnlyList<string> errors)
    {
        var functions = new List<CompiledPlotFunction>();
        var messages = new List<string>();
        IReadOnlyDictionary<string, double> variables = _session.Calculator.GetVariablesSnapshot();

        PlotFunctionDefinition[] definitions = _slots
            .Where(s => s.IsShown && !string.IsNullOrWhiteSpace(s.Input.Text))
            .Select(s => new PlotFunctionDefinition(s.DefaultName, Parentheses.Close(s.Input.Text), s.Color, s.VisibilitySwitch.IsOn, s.Thickness))
            .ToArray();
        IReadOnlyDictionary<string, PlotFunctionBody> callable = PlotFunctionCompiler.CollectFunctions(definitions, variables);

        foreach (PlotFunctionDefinition definition in definitions)
        {
            try
            {
                functions.Add(PlotFunctionCompiler.Compile(definition, variables, _session.Calculator.AngleUnit, callable));
            }
            catch (ExpressionException ex)
            {
                messages.Add($"{definition.DefaultName} : {ErrorMessageFormatter.Format(ex)}");
            }
        }

        errors = messages;
        return functions;
    }

    /// <summary>
    /// Gets whether both axes must have the same scale: only useful to equations, whose circles would look like ellipses.
    /// </summary>
    private bool UsesEqualScale(IReadOnlyList<CompiledPlotFunction> functions)
        => _settingsProvider.GetSetting(SharedSettings.EqualScale) && functions.Any(f => f.IsVisible && f.IsEquation);

    /// <summary>
    /// Gets the region drawn in the exported images.
    /// </summary>
    private Viewport GetImageViewport(bool equalScale)
        => equalScale ? _viewport.FitScale(AppConstants.ExportWidth, AppConstants.ExportHeight) : _viewport;

    /// <summary>
    /// Lists the remarkable points of the analyzed range.
    /// </summary>
    private void RefreshPoints(IReadOnlyList<PointOfInterest> points)
    {
        _pointsGrid.Title(string.Format(
            CultureInfo.CurrentCulture,
            Strings.PointsAnalyzedRange,
            NumberFormatter.Format(_viewport.XMin, 6),
            NumberFormatter.Format(_viewport.XMax, 6)));

        IUIDataGridRow[] rows = points
            .OrderBy(p => p.FunctionName, StringComparer.Ordinal)
            .ThenBy(p => p.Kind)
            .ThenBy(p => p.X)
            .Select(p => Row(
                p,
                Cell(PointOfInterestFormatter.DescribeKind(p.Kind)),
                Cell(p.OtherFunctionName is null ? p.FunctionName : $"{p.FunctionName} ∩ {p.OtherFunctionName}"),
                Cell(NumberFormatter.Format(p.X, 10)),
                Cell(NumberFormatter.Format(p.Y, 10))))
            .ToArray();
        _pointsGrid.WithRows(rows);
    }

    /// <summary>
    /// Renders the current graph as an image and asks the user where to save it.
    /// Exports always use the light theme, which suits documentation and tickets.
    /// </summary>
    private async ValueTask ExportAsync(ExportFormat format)
    {
        try
        {
            IReadOnlyList<CompiledPlotFunction> functions = CompileFunctions(out _);
            bool showPoints = _settingsProvider.GetSetting(SharedSettings.ShowPointsOfInterest);
            Viewport viewport = GetImageViewport(UsesEqualScale(functions));
            IReadOnlyList<PointOfInterest> points = showPoints ? FunctionAnalyzer.Analyze(functions, viewport) : [];
            var scene = new PlotScene(functions, points, viewport, PlotTheme.Light, PointOfInterestFormatter.DescribePoint);

            byte[] content = GraphExportService.Render(scene, format, AppConstants.ExportWidth, AppConstants.ExportHeight);
            bool saved = await _fileStorageService.SaveAsync(content, GraphExportService.GetFileExtension(format));
            if (saved)
            {
                _logger.LogGraphExported(format.ToString(), content.LongLength);
                _exportInfoBar.Success().Title(string.Empty).Description(Strings.ExportSucceeded).Open();
            }
        }
        catch (Exception ex)
        {
            _logger.LogGraphExportFailed(ex, format.ToString());
            _exportInfoBar.Error().Title(string.Empty)
                .Description(string.Format(CultureInfo.CurrentCulture, Strings.ExportFailed, ex.Message))
                .Open();
        }
    }

    /// <summary>
    /// Gets the localized name of a color of <see cref="PlotColors.Choices"/>.
    /// </summary>
    internal static string GetColorName(string key)
        => Strings.ResourceManager.GetString("Color" + key, CultureInfo.CurrentUICulture) ?? key;

    /// <summary>
    /// Gathers the localized texts of the interactive plotter.
    /// </summary>
    private static PlotterTexts CreatePlotterTexts()
        => new(
            Strings.PointRoot,
            Strings.PointYIntercept,
            Strings.PointMinimum,
            Strings.PointMaximum,
            Strings.PointIntersection,
            Strings.PlotterHint,
            Strings.PlotterNoFunction);

    /// <summary>Columns of a curve slot.</summary>
    private enum SlotColumn
    {
        Input,
        Style,
        Switch,
        Remove,
    }

    /// <summary>Single row of a curve slot.</summary>
    private enum SlotRow
    {
        Single,
    }

    /// <summary>
    /// The controls and state of one curve.
    /// </summary>
    private sealed class PlotSlot
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PlotSlot"/> class.
        /// </summary>
        /// <param name="index">The zero-based position of the slot.</param>
        /// <param name="defaultName">The function name used when the input does not define one.</param>
        /// <param name="color">The color of the curve.</param>
        public PlotSlot(int index, string defaultName, string color)
        {
            Index = index;
            DefaultName = defaultName;
            Color = color;
            Input = SingleLineTextInput("gc-function-" + defaultName);
            StyleButton = Button("gc-style-" + defaultName);
        }

        /// <summary>Gets the zero-based position of the slot.</summary>
        public int Index { get; }

        /// <summary>Gets the default function name (f, g, h...).</summary>
        public string DefaultName { get; }

        /// <summary>Gets or sets the color of the curve, as a hex value.</summary>
        public string Color { get; set; }

        /// <summary>Gets or sets whether the slot is displayed in the panel.</summary>
        public bool IsShown { get; set; }

        /// <summary>Gets the definition input.</summary>
        public IUISingleLineTextInput Input { get; }

        /// <summary>Gets or sets the line width of the curve, in pixels.</summary>
        public double Thickness { get; set; } = AppConstants.DefaultCurveThickness;

        /// <summary>Gets the button opening the color and thickness dialog.</summary>
        public IUIButton StyleButton { get; }

        /// <summary>Gets the visibility switch of the curve.</summary>
        public IUISwitch VisibilitySwitch { get; } = Switch();

        /// <summary>Gets the button clearing and hiding the slot.</summary>
        public IUIButton RemoveButton { get; } = Button();

        /// <summary>Gets the grid holding the controls of the slot.</summary>
        public IUIGrid Container { get; } = Grid();
    }
}

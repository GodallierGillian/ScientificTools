using System.ComponentModel.Composition;
using System.Globalization;
using DevToys.Api;
using Microsoft.Extensions.Logging;
using ScientificTools.Core.Units;
using ScientificTools.Models.Units;
using ScientificTools.Resources;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;
using ScientificTools.Utils.Logging;
using static DevToys.Api.GUI;

namespace ScientificTools.UI.UnitConverter;

/// <summary>
/// Graphical tool "Unit converter".
/// <para>Layout, from top to bottom:</para>
/// <list type="number">
///   <item>category selector (one button per category, the selected one is highlighted);</item>
///   <item>value input, with the source unit drop-down in its command bar;</item>
///   <item>options: number of decimal places and copy mode;</item>
///   <item>error / notification bars;</item>
///   <item>results: every unit of the category at once, in two columns (SI base 10 | IEC base 2 for data
///         units, metric | imperial for physical units), each with a copy button.</item>
/// </list>
/// The result rows of every category are built once; switching category only shows / hides them.
/// </summary>
[Export(typeof(IGuiTool))]
[Name(UnitConstants.ToolName)]
[ToolDisplayInformation(
    IconFontName = UnitConstants.FluentIconFont,
    IconGlyph = UnitConstants.Icons.Ruler,
    GroupName = AppConstants.ToolGroupName,
    ResourceManagerAssemblyIdentifier = nameof(ScientificToolsResourceAssemblyIdentifier),
    ResourceManagerBaseName = UnitConstants.ResourceBaseName,
    ShortDisplayTitleResourceName = nameof(Strings.UnitsShortDisplayTitle),
    LongDisplayTitleResourceName = nameof(Strings.UnitsLongDisplayTitle),
    DescriptionResourceName = nameof(Strings.UnitsDescription),
    AccessibleNameResourceName = nameof(Strings.UnitsAccessibleName),
    SearchKeywordsResourceName = nameof(Strings.UnitsSearchKeywords))]
[AcceptedDataTypeName(UnitConstants.DataTypes.Quantity)]
internal sealed class UnitConverterGuiTool : IGuiTool, IDisposable
{
    private static readonly SettingDefinition<UnitCategory> CategorySetting
        = new(
            name: UnitConstants.Settings.Category,
            defaultValue: UnitCategory.DataStorage,
            serialize: category => category.ToString(),
            deserialize: text => Enum.TryParse(text, out UnitCategory category) ? category : UnitCategory.DataStorage);

    private static readonly SettingDefinition<string> LastInputSetting
        = new(name: UnitConstants.Settings.LastInput, defaultValue: UnitConstants.DefaultInput);

    private static readonly SettingDefinition<int> PrecisionSetting
        = new(
            name: UnitConstants.Settings.Precision,
            defaultValue: UnitConstants.Limits.DefaultDecimals,
            serialize: code => code.ToString(CultureInfo.InvariantCulture),
            deserialize: text => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int code)
                ? code
                : UnitConstants.Limits.DefaultDecimals);

    private static readonly SettingDefinition<bool> CopyWithSymbolSetting
        = new(name: UnitConstants.Settings.CopyWithSymbol, defaultValue: false);

    /// <summary>Rows of the main grid.</summary>
    private enum MainRow { Categories, Input, Options, Bars, Results }

    /// <summary>Single column of the main grid.</summary>
    private enum MainColumn { Content }

    /// <summary>Single row of the two-column grids (options, results).</summary>
    private enum SingleRow { Content }

    /// <summary>Columns of the options grid.</summary>
    private enum OptionColumn { Precision, CopyMode }

    /// <summary>UI elements of one result row.</summary>
    /// <param name="Unit">Unit displayed by the row.</param>
    /// <param name="Setting">Card of the row (title = unit name, description = symbols).</param>
    /// <param name="ValueLabel">Label holding the converted value.</param>
    private sealed record ResultRow(UnitDefinition Unit, IUISetting Setting, IUILabel ValueLabel);

    private readonly ILogger _logger;
    private readonly ISettingsProvider _settings;
    private readonly IClipboard _clipboard;
    private readonly UnitConversionService _service = new();

    private readonly IUISingleLineTextInput _input = SingleLineTextInput("uc-input");
    private readonly IUISelectDropDownList _sourceUnitList = SelectDropDownList("uc-source-unit");
    private readonly IUIInfoBar _errorBar = InfoBar("uc-error");
    private readonly IUIInfoBar _notificationBar = InfoBar("uc-notification");
    private readonly Dictionary<UnitCategory, IUIButton> _categoryButtons = [];
    private readonly Dictionary<UnitCategory, IUIGrid> _resultPanels = [];
    private readonly Dictionary<string, ResultRow> _rows = new(StringComparer.Ordinal);
    private readonly Dictionary<string, NumericValue> _lastResults = new(StringComparer.Ordinal);

    private UIToolView? _view;
    private UnitCategory _category;
    private UnitDefinition? _sourceUnit;
    private bool _isSyncingUnitList;
    private CancellationTokenSource? _notificationCts;

    /// <summary>Creates the tool; the DevToys services are injected by MEF.</summary>
    /// <param name="settings">Settings storage (category, source units, last input, options).</param>
    /// <param name="clipboard">Clipboard, used by the copy buttons.</param>
    [ImportingConstructor]
    public UnitConverterGuiTool(ISettingsProvider settings, IClipboard clipboard)
    {
        _logger = this.Log();
        _settings = settings;
        _clipboard = clipboard;
    }

    /// <summary>Builds (once) and returns the view of the tool.</summary>
    public UIToolView View
    {
        get
        {
            if (_view is not null)
                return _view;

            _category = _settings.GetSetting(CategorySetting);
            if (_service.Units.GetUnits(_category).Count == 0)
                _category = UnitCategory.DataStorage;

            _sourceUnit = LoadSourceUnit(_category);

            _input
                .Title(Strings.InputTitle)
                .CommandBarExtraContent(_sourceUnitList)
                .OnTextChanged(OnInputChanged);

            _sourceUnitList.OnItemSelected(OnSourceUnitSelected);

            _errorBar
                .Warning()
                .NonClosable()
                .Title(Strings.InvalidInputTitle);

            _notificationBar
                .Success()
                .Closable();

            _view = new UIToolView(
                isScrollable: true,
                Grid()
                    .RowMediumSpacing()
                    .Rows(
                        (MainRow.Categories, UIGridLength.Auto),
                        (MainRow.Input, UIGridLength.Auto),
                        (MainRow.Options, UIGridLength.Auto),
                        (MainRow.Bars, UIGridLength.Auto),
                        // Takes the remaining height: shared between automatic rows, it would stretch the category buttons.
                        (MainRow.Results, new UIGridLength(1, UIGridUnitType.Fraction)))
                    .Columns(
                        (MainColumn.Content, new UIGridLength(1, UIGridUnitType.Fraction)))
                    .Cells(
                        Cell(MainRow.Categories, MainColumn.Content, BuildCategorySelector()),
                        Cell(MainRow.Input, MainColumn.Content, _input),
                        Cell(MainRow.Options, MainColumn.Content, BuildOptions()),
                        Cell(MainRow.Bars, MainColumn.Content, Stack().Vertical().SmallSpacing().WithChildren(_errorBar, _notificationBar)),
                        Cell(MainRow.Results, MainColumn.Content, BuildResultPanels())));

            ApplyCategory();
            _input.Text(_settings.GetSetting(LastInputSetting));
            Refresh();

            return _view;
        }
    }

    /// <summary>
    /// Called by DevToys when the smart detection found a quantity (e.g. "1.5 GiB") in the clipboard:
    /// the quantity is typed in the input, which selects its category and unit.
    /// </summary>
    /// <param name="dataTypeName">Detected data type.</param>
    /// <param name="parsedData">Detected text.</param>
    public void OnDataReceived(string dataTypeName, object? parsedData)
    {
        if (dataTypeName != UnitConstants.DataTypes.Quantity || parsedData is not string text)
            return;

        _settings.SetSetting(LastInputSetting, text.Trim());
        if (_view is null)
            return; // The view will be built with the saved input.

        _input.Text(text.Trim());
        Refresh();
    }

    /// <summary>Cancels the pending notification.</summary>
    public void Dispose()
    {
        _notificationCts?.Cancel();
        _notificationCts?.Dispose();
        _notificationCts = null;
    }

    // ---------------------------------------------------------------- View construction

    /// <summary>Builds the category selector: one button per category, wrapped on narrow windows.</summary>
    /// <returns>The selector.</returns>
    private IUIElement BuildCategorySelector()
    {
        IUIElement[] buttons = _service.Units
            .GetCategories()
            .Select(category =>
            {
                IUIButton button = Button("uc-category-" + category)
                    .Icon(UnitConstants.FluentIconFont, CategoryGlyph(category))
                    .Text(UnitTexts.CategoryName(category))
                    .OnClick(() => OnCategoryClicked(category));
                _categoryButtons[category] = button;
                return (IUIElement)button;
            })
            .ToArray();

        return Wrap("uc-categories").SmallSpacing().WithChildren(buttons);
    }

    /// <summary>Builds the option cards (decimal places, copy mode), side by side.</summary>
    /// <returns>The options grid.</returns>
    private IUIElement BuildOptions()
    {
        IUIDropDownListItem[] precisionItems = UnitConstants.Limits.DecimalChoices
            .Select(code => Item(
                code == Precision.ExactCode ? Strings.PrecisionExact : code.ToString(CultureInfo.CurrentCulture),
                code))
            .ToArray();

        IUISetting precision = Setting("uc-precision")
            .Icon(UnitConstants.FluentIconFont, UnitConstants.Icons.Calculator)
            .Title(Strings.PrecisionTitle)
            .Description(Strings.PrecisionDescription)
            .Handle(_settings, PrecisionSetting, OnPrecisionChanged, precisionItems);

        IUISetting copyMode = Setting("uc-copy-mode")
            .Icon(UnitConstants.FluentIconFont, UnitConstants.Icons.Copy)
            .Title(Strings.CopyModeTitle)
            .Description(Strings.CopyModeDescription)
            .Handle(_settings, CopyWithSymbolSetting, Strings.CopyModeOn, Strings.CopyModeOff, OnCopyModeChanged);

        return Grid("uc-options")
            .ColumnMediumSpacing()
            .Rows((SingleRow.Content, UIGridLength.Auto))
            .Columns(
                (OptionColumn.Precision, new UIGridLength(1, UIGridUnitType.Fraction)),
                (OptionColumn.CopyMode, new UIGridLength(1, UIGridUnitType.Fraction)))
            .Cells(
                Cell(SingleRow.Content, OptionColumn.Precision, precision),
                Cell(SingleRow.Content, OptionColumn.CopyMode, copyMode));
    }

    /// <summary>Builds the result panel of every category (only the selected one is visible).</summary>
    /// <returns>A stack holding every panel.</returns>
    private IUIElement BuildResultPanels()
    {
        IUIElement[] panels = _service.Units
            .GetCategories()
            .Select(category =>
            {
                IUIGrid panel = BuildResultPanel(category);
                _resultPanels[category] = panel;
                return (IUIElement)panel;
            })
            .ToArray();

        return Stack("uc-results").Vertical().NoSpacing().WithChildren(panels);
    }

    /// <summary>Builds the two-column result panel of a category.</summary>
    /// <param name="category">Category.</param>
    /// <returns>The panel.</returns>
    private IUIGrid BuildResultPanel(UnitCategory category)
    {
        IReadOnlyList<UnitDefinition> units = _service.Units.GetUnits(category);

        IUIGridCell[] cells = Enum.GetValues<UnitColumn>()
            .Select(column =>
            {
                IUIElement[] children = units
                    .Where(unit => unit.Column == column)
                    .Select(BuildResultRow)
                    .Prepend(Label().Style(UILabelStyle.BodyStrong).Text(UnitTexts.ColumnTitle(category, column)))
                    .ToArray();

                return Cell(SingleRow.Content, column, Stack().Vertical().SmallSpacing().WithChildren(children));
            })
            .ToArray();

        return Grid("uc-panel-" + category)
            .ColumnMediumSpacing()
            .Rows((SingleRow.Content, UIGridLength.Auto))
            .Columns(
                (UnitColumn.Primary, new UIGridLength(1, UIGridUnitType.Fraction)),
                (UnitColumn.Secondary, new UIGridLength(1, UIGridUnitType.Fraction)))
            .Cells(cells);
    }

    /// <summary>Builds the card of one unit: name and symbols on the left, value and copy button on the right.</summary>
    /// <param name="unit">Unit displayed by the row.</param>
    /// <returns>The card.</returns>
    private IUIElement BuildResultRow(UnitDefinition unit)
    {
        IUILabel valueLabel = Label("uc-value-" + unit.Id)
            .Style(UILabelStyle.BodyStrong)
            .AlignVertically(UIVerticalAlignment.Center);

        IUIButton copyButton = Button("uc-copy-" + unit.Id)
            .Icon(UnitConstants.FluentIconFont, UnitConstants.Icons.Copy)
            .OnClick(() => OnCopyClickedAsync(unit));

        IUISetting setting = Setting("uc-row-" + unit.Id)
            .Title(UnitTexts.Name(unit))
            .Description(UnitTexts.SymbolLine(unit))
            .InteractiveElement(Stack().Horizontal().SmallSpacing().WithChildren(valueLabel, copyButton));

        _rows[unit.Id] = new ResultRow(unit, setting, valueLabel);
        return setting;
    }

    // ---------------------------------------------------------------- Events

    /// <summary>Recomputes the results when the input changes, and remembers it.</summary>
    /// <param name="text">New text of the input.</param>
    private void OnInputChanged(string text)
    {
        _settings.SetSetting(LastInputSetting, text ?? string.Empty);
        Refresh();
    }

    /// <summary>
    /// Switches to another category. A unit typed in the input (e.g. "1.5 GiB") belongs to the previous category:
    /// it is removed so that the number is converted from the source unit of the new category.
    /// </summary>
    /// <param name="category">Clicked category.</param>
    private void OnCategoryClicked(UnitCategory category)
    {
        if (category == _category)
            return;

        SetCategory(category);

        if (_service.TryParse(_input.Text, preferredCategory: null, out ParsedQuantity? quantity)
            && quantity?.Unit is UnitDefinition typedUnit
            && typedUnit.Category != category)
        {
            _input.Text(quantity.NumberText);
        }

        Refresh();
    }

    /// <summary>
    /// Changes the source unit. A unit typed in the input is removed, otherwise it would take over again.
    /// </summary>
    /// <param name="item">Selected item (its value is a <see cref="UnitDefinition"/>).</param>
    private void OnSourceUnitSelected(IUIDropDownListItem? item)
    {
        if (_isSyncingUnitList
            || item?.Value is not UnitDefinition unit
            || unit.Category != _category
            || unit.Id == _sourceUnit?.Id)
        {
            return;
        }

        SetSourceUnit(unit, syncUnitList: false);

        if (_service.TryParse(_input.Text, _category, out ParsedQuantity? quantity) && quantity?.Unit is not null)
            _input.Text(quantity.NumberText);

        Refresh();
    }

    /// <summary>Re-renders the values with the new number of decimal places.</summary>
    /// <param name="code">Number of decimals, or <see cref="Precision.ExactCode"/>.</param>
    private void OnPrecisionChanged(int code) => Refresh();

    /// <summary>Nothing to refresh: the copy mode is read (from the settings) when a copy button is clicked.</summary>
    /// <param name="withSymbol">True when the copy buttons append the symbol.</param>
    private void OnCopyModeChanged(bool withSymbol)
    {
    }

    /// <summary>Copies the value of a unit, with or without its symbol depending on the copy mode.</summary>
    /// <param name="unit">Unit of the clicked row.</param>
    /// <returns>A task that completes when the clipboard has been updated.</returns>
    private async ValueTask OnCopyClickedAsync(UnitDefinition unit)
    {
        if (!_lastResults.TryGetValue(unit.Id, out NumericValue value))
            return;

        Precision precision = CurrentPrecision();
        string text = _settings.GetSetting(CopyWithSymbolSetting)
            ? ValueFormatter.FormatForCopy(value, precision, UnitTexts.Symbol(unit))
            : ValueFormatter.FormatForCopy(value, precision);

        try
        {
            await _clipboard.SetClipboardTextAsync(text);
            ShowNotification(Strings.CopiedTitle, text);
        }
        catch (Exception ex)
        {
            _logger.LogUnexpectedError(ex, "copy");
        }
    }

    // ---------------------------------------------------------------- State

    /// <summary>
    /// Parses the input, adopts the unit typed after the number (switching category if needed),
    /// then converts the value into every unit of the category.
    /// </summary>
    private void Refresh()
    {
        string text = _input.Text ?? string.Empty;
        _lastResults.Clear();

        if (string.IsNullOrWhiteSpace(text))
        {
            _errorBar.Close();
            ClearValues();
            return;
        }

        try
        {
            ParsedQuantity quantity = _service.Parse(text, _category);
            if (quantity.Unit is UnitDefinition typedUnit)
            {
                if (typedUnit.Category != _category)
                    SetCategory(typedUnit.Category);

                if (typedUnit.Id != _sourceUnit?.Id)
                    SetSourceUnit(typedUnit, syncUnitList: true);
            }

            UnitDefinition source = _sourceUnit ?? _service.Units.GetDefaultUnit(_category);
            Precision precision = CurrentPrecision();
            CultureInfo culture = CultureInfo.CurrentCulture;

            foreach (ConversionResult result in _service.ConvertAll(quantity.Value, source))
            {
                _lastResults[result.Unit.Id] = result.Value;
                if (_rows.TryGetValue(result.Unit.Id, out ResultRow? row))
                    row.ValueLabel.Text(ValueFormatter.FormatForDisplay(result.Value, precision, culture));
            }

            _errorBar.Close();
            _logger.LogConversion(_category, source.Id);
        }
        catch (InvalidQuantityException)
        {
            _logger.LogInvalidInput();
            ShowError(Strings.InvalidInputDescription);
        }
        catch (UnknownUnitException ex)
        {
            _logger.LogUnknownUnit();
            ShowError(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogUnexpectedError(ex, nameof(Refresh));
            ShowError(ex.Message);
        }
    }

    /// <summary>Selects a category: remembers it, loads its source unit and updates the view.</summary>
    /// <param name="category">Category to select.</param>
    private void SetCategory(UnitCategory category)
    {
        _category = category;
        _settings.SetSetting(CategorySetting, category);
        _sourceUnit = LoadSourceUnit(category);
        ApplyCategory();
    }

    /// <summary>Selects the source unit: remembers it (per category) and updates the view.</summary>
    /// <param name="unit">New source unit.</param>
    /// <param name="syncUnitList">True to also select it in the drop-down (when it was typed in the input).</param>
    private void SetSourceUnit(UnitDefinition unit, bool syncUnitList)
    {
        _sourceUnit = unit;
        _settings.SetSetting(SourceUnitSetting(unit.Category), unit.Id);

        if (syncUnitList)
            SelectSourceUnitInList();

        UpdateSourceMarker();
    }

    /// <summary>
    /// Updates the view for the current category: highlighted button, drop-down items, visible panel.
    /// </summary>
    private void ApplyCategory()
    {
        foreach ((UnitCategory category, IUIButton button) in _categoryButtons)
        {
            if (category == _category)
                button.AccentAppearance();
            else
                button.NeutralAppearance();
        }

        foreach ((UnitCategory category, IUIGrid panel) in _resultPanels)
        {
            if (category == _category)
                panel.Show();
            else
                panel.Hide();
        }

        _isSyncingUnitList = true;
        try
        {
            _sourceUnitList.WithItems(
                _service.Units
                    .GetUnits(_category)
                    .Select(unit => Item($"{UnitTexts.Name(unit)} ({UnitTexts.Symbol(unit)})", unit))
                    .ToArray());
        }
        finally
        {
            _isSyncingUnitList = false;
        }

        SelectSourceUnitInList();
        UpdateSourceMarker();
    }

    /// <summary>Selects the current source unit in the drop-down without triggering its handler.</summary>
    private void SelectSourceUnitInList()
    {
        IUIDropDownListItem? item = _sourceUnitList.Items?
            .FirstOrDefault(i => i.Value is UnitDefinition unit && unit.Id == _sourceUnit?.Id);
        if (item is null)
            return;

        _isSyncingUnitList = true;
        try
        {
            _sourceUnitList.Select(item);
        }
        finally
        {
            _isSyncingUnitList = false;
        }
    }

    /// <summary>Appends "source unit" to the description of the source row, and removes it from the others.</summary>
    private void UpdateSourceMarker()
    {
        foreach (ResultRow row in _rows.Values.Where(r => r.Unit.Category == _category))
        {
            string symbols = UnitTexts.SymbolLine(row.Unit);
            row.Setting.Description(
                row.Unit.Id == _sourceUnit?.Id ? $"{symbols} · {Strings.SourceUnitMarker}" : symbols);
        }
    }

    /// <summary>Empties every value label of the current category.</summary>
    private void ClearValues()
    {
        foreach (ResultRow row in _rows.Values.Where(r => r.Unit.Category == _category))
            row.ValueLabel.Text(string.Empty);
    }

    /// <summary>Shows the error bar and empties the values (so that no stale result can be copied).</summary>
    /// <param name="description">Error detail.</param>
    private void ShowError(string description)
    {
        _lastResults.Clear();
        ClearValues();
        _errorBar.Description(description).Open();
    }

    /// <summary>Shows a notification that closes itself after a short delay.</summary>
    /// <param name="title">Title of the notification.</param>
    /// <param name="description">Detail (copied value).</param>
    private void ShowNotification(string title, string description)
    {
        _notificationCts?.Cancel();
        _notificationCts?.Dispose();
        _notificationCts = new CancellationTokenSource();
        CancellationToken token = _notificationCts.Token;

        _notificationBar.Title(title).Description(description).Open();

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(UnitConstants.Limits.NotificationDurationMs, token);
                _notificationBar.Close();
            }
            catch (OperationCanceledException)
            {
                // A newer notification replaced this one.
            }
        });
    }

    // ---------------------------------------------------------------- Helpers

    /// <summary>Returns the precision selected in the options.</summary>
    /// <returns>The current precision.</returns>
    private Precision CurrentPrecision()
    {
        int code = _settings.GetSetting(PrecisionSetting);
        return Precision.FromCode(Math.Min(code, UnitConstants.Limits.MaxDecimals));
    }

    /// <summary>Returns the source unit saved for a category, or its default unit.</summary>
    /// <param name="category">Category.</param>
    /// <returns>The source unit.</returns>
    private UnitDefinition LoadSourceUnit(UnitCategory category)
    {
        UnitDefinition? saved = _service.Units.FindById(_settings.GetSetting(SourceUnitSetting(category)));
        return saved is not null && saved.Category == category
            ? saved
            : _service.Units.GetDefaultUnit(category);
    }

    /// <summary>Returns the setting that stores the source unit of a category.</summary>
    /// <param name="category">Category.</param>
    /// <returns>The setting definition (empty by default, i.e. the default unit of the category).</returns>
    private static SettingDefinition<string> SourceUnitSetting(UnitCategory category)
        => new(name: UnitConstants.Settings.SourceUnitPrefix + category, defaultValue: string.Empty);

    /// <summary>Returns the icon of a category.</summary>
    /// <param name="category">Category.</param>
    /// <returns>A FluentSystemIcons glyph.</returns>
    private static char CategoryGlyph(UnitCategory category) => category switch
    {
        UnitCategory.DataStorage => UnitConstants.Icons.Database,
        UnitCategory.DataTransferRate => UnitConstants.Icons.ArrowSwap,
        UnitCategory.Mass => UnitConstants.Icons.Scales,
        UnitCategory.Volume => UnitConstants.Icons.Beaker,
        UnitCategory.Speed => UnitConstants.Icons.TopSpeed,
        UnitCategory.Length => UnitConstants.Icons.Ruler,
        UnitCategory.Temperature => UnitConstants.Icons.Temperature,
        UnitCategory.Time => UnitConstants.Icons.Timer,
        _ => UnitConstants.Icons.Ruler,
    };
}

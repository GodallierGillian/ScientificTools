using System.Globalization;
using DevToys.Api;
using ScientificTools.Core.Graphing;
using ScientificTools.Core.Graphing.Rendering;
using ScientificTools.Models;
using ScientificTools.Models.Graphing;
using ScientificTools.Resources;
using ScientificTools.Utils.Constants;
using static DevToys.Api.GUI;

namespace ScientificTools.UI.GraphingCalculator;

/// <summary>
/// Dialog opened by the gear button of a curve: color (preset, hexadecimal or red/green/blue) and line width.
/// Every change is applied to the graph at once.
/// </summary>
internal sealed partial class GraphingCalculatorGuiTool
{
    /// <summary>
    /// Opens the color and thickness dialog of a curve.
    /// </summary>
    private async ValueTask OpenCurveStyleDialogAsync(PlotSlot slot)
    {
        if (_view is null)
        {
            return;
        }

        var editor = new CurveStyleEditor(this, slot);
        IUIButton closeButton = Button().AccentAppearance().Text(Strings.CloseButton);
        UIDialog dialog = await _view.OpenDialogAsync(editor.Content, closeButton, isDismissible: true);
        closeButton.OnClick(dialog.Close);
    }

    /// <summary>
    /// The controls of the dialog, kept in sync with each other and with the curve.
    /// </summary>
    private sealed class CurveStyleEditor
    {
        private readonly GraphingCalculatorGuiTool _tool;
        private readonly PlotSlot _slot;
        private readonly IUIDropDownListItem[] _presetItems;
        private readonly IUISelectDropDownList _presetList = SelectDropDownList();
        private readonly IUISingleLineTextInput _hexInput = SingleLineTextInput();
        private readonly IUINumberInput _redInput = NumberInput();
        private readonly IUINumberInput _greenInput = NumberInput();
        private readonly IUINumberInput _blueInput = NumberInput();
        private readonly IUINumberInput _thicknessInput = NumberInput();
        private readonly IUIInfoBar _hexErrorBar = InfoBar();
        private readonly IUIWebView _preview = WebView();

        /// <summary>True while the controls are being updated by code, to ignore their change events.</summary>
        private bool _synchronizing;

        /// <summary>
        /// Initializes a new instance of the <see cref="CurveStyleEditor"/> class.
        /// </summary>
        /// <param name="tool">The tool, to refresh the graph.</param>
        /// <param name="slot">The edited curve.</param>
        public CurveStyleEditor(GraphingCalculatorGuiTool tool, PlotSlot slot)
        {
            _tool = tool;
            _slot = slot;

            // The last item stands for any color that is not a preset.
            _presetItems = PlotColors.Choices
                .Select(c => Item(GetColorName(c.Key), c.Hex))
                .Append(Item(Strings.CustomColor, string.Empty))
                .ToArray();

            _presetList.Title(Strings.PresetColorsTitle).WithItems(_presetItems).OnItemSelected(OnPresetSelected);
            _hexInput.Title(Strings.HexColorTitle).OnTextChanged(OnHexChanged);
            ConfigureComponent(_redInput, Strings.RedTitle);
            ConfigureComponent(_greenInput, Strings.GreenTitle);
            ConfigureComponent(_blueInput, Strings.BlueTitle);
            _thicknessInput
                .Title(Strings.ThicknessTitle)
                .Minimum(AppConstants.MinCurveThickness)
                .Maximum(AppConstants.MaxCurveThickness)
                .Step(0.5)
                .Value(slot.Thickness)
                .OnValueChanged(OnThicknessChanged);
            _hexErrorBar.Warning().NonClosable().ShowIcon().Description(Strings.InvalidHexColor).Close();

            Content = Stack()
                .Vertical()
                .MediumSpacing()
                .WithChildren(
                    Label().Style(UILabelStyle.Subtitle).Text(string.Format(CultureInfo.CurrentCulture, Strings.CurveStyleTitle, slot.DefaultName)),
                    _presetList,
                    _hexInput,
                    _hexErrorBar,
                    Wrap().MediumSpacing().WithChildren(_redInput, _greenInput, _blueInput),
                    _thicknessInput,
                    _preview);

            ShowColor(slot.Color, updateHexInput: true);
        }

        /// <summary>
        /// Gets the content of the dialog.
        /// </summary>
        public IUIElement Content { get; }

        /// <summary>
        /// Sets up a red, green or blue input.
        /// </summary>
        private void ConfigureComponent(IUINumberInput input, string title)
            => input.Title(title).Minimum(0).Maximum(255).Step(1).OnValueChanged(_ => OnComponentChanged());

        /// <summary>
        /// Applies a preset color.
        /// </summary>
        private void OnPresetSelected(IUIDropDownListItem? item)
        {
            if (!_synchronizing && item?.Value is string { Length: > 0 } hex)
            {
                Apply(hex, updateHexInput: true);
            }
        }

        /// <summary>
        /// Applies a color typed in hexadecimal, as soon as it is complete and valid.
        /// </summary>
        private void OnHexChanged(string text)
        {
            if (_synchronizing)
            {
                return;
            }

            if (PlotColors.TryNormalizeHex(text, out string? hex))
            {
                _hexErrorBar.Close();

                // The text being typed is left as is; only the other controls follow.
                Apply(hex!, updateHexInput: false);
            }
            else
            {
                _hexErrorBar.Open();
            }
        }

        /// <summary>
        /// Applies the color made of the red, green and blue inputs.
        /// </summary>
        private void OnComponentChanged()
        {
            if (!_synchronizing)
            {
                Apply(PlotColors.ToHex(_redInput.Value, _greenInput.Value, _blueInput.Value), updateHexInput: true);
            }
        }

        /// <summary>
        /// Applies a line width.
        /// </summary>
        private void OnThicknessChanged(double value)
        {
            if (_synchronizing || !double.IsFinite(value))
            {
                return;
            }

            _slot.Thickness = Math.Clamp(value, AppConstants.MinCurveThickness, AppConstants.MaxCurveThickness);
            RenderPreview();
            _tool.RequestGraphUpdate(immediate: false);
        }

        /// <summary>
        /// Gives a new color to the curve and refreshes the dialog and the graph.
        /// </summary>
        private void Apply(string hex, bool updateHexInput)
        {
            if (hex == _slot.Color)
            {
                ShowColor(hex, updateHexInput);
                return;
            }

            _slot.Color = hex;
            ShowColor(hex, updateHexInput);
            _tool.RequestGraphUpdate(immediate: false);
        }

        /// <summary>
        /// Shows a color in every control of the dialog, without raising their change handlers.
        /// </summary>
        private void ShowColor(string hex, bool updateHexInput)
        {
            _synchronizing = true;
            try
            {
                int preset = Array.FindIndex(_presetItems, item => Equals(item.Value, hex));
                _presetList.Select(preset >= 0 ? preset : _presetItems.Length - 1);

                if (updateHexInput)
                {
                    _hexInput.Text(hex);
                    _hexErrorBar.Close();
                }

                (int red, int green, int blue) = PlotColors.ToRgb(hex);
                _redInput.Value(red);
                _greenInput.Value(green);
                _blueInput.Value(blue);
            }
            finally
            {
                _synchronizing = false;
            }

            RenderPreview();
        }

        /// <summary>
        /// Draws a sample line with the color and width of the curve, on the background of the graph.
        /// </summary>
        /// <remarks>
        /// The color comes from <see cref="PlotColors"/> (normalized), so it is safe in a style attribute. No script is needed.
        /// </remarks>
        private void RenderPreview()
        {
            PlotTheme theme = _tool._themeListener.ActualAppTheme == ApplicationTheme.Dark ? PlotTheme.Dark : PlotTheme.Light;
            string thickness = _slot.Thickness.ToString("0.##", CultureInfo.InvariantCulture);
            _preview.RenderHTML(
                "<div style=\"position:fixed;inset:0;display:flex;align-items:center;padding:0 16px;"
                + $"background:{theme.Background};border-radius:6px\">"
                + $"<div style=\"width:100%;height:{thickness}px;background:{_slot.Color};border-radius:{thickness}px\"></div></div>");
        }
    }
}

using DevToys.Api;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Resources;
using static DevToys.Api.GUI;

namespace ScientificTools.UI.Shared;

/// <summary>
/// Angle unit setting of both calculators: two buttons, the current unit being highlighted.
/// </summary>
/// <remarks>
/// Unlike a drop-down bound to the setting, it can follow a change made by the other calculator, and the keypad can
/// click its buttons.
/// </remarks>
internal sealed class AngleUnitSelector
{
    private readonly ISettingsProvider _settingsProvider;
    private readonly IUIButton _degreesButton;
    private readonly IUIButton _radiansButton;
    private readonly Action<AngleUnit> _onChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="AngleUnitSelector"/> class.
    /// </summary>
    /// <param name="idPrefix">The prefix of the identifiers of the buttons.</param>
    /// <param name="settingsProvider">Persists the unit.</param>
    /// <param name="onChanged">Called when the user picks another unit.</param>
    public AngleUnitSelector(string idPrefix, ISettingsProvider settingsProvider, Action<AngleUnit> onChanged)
    {
        _settingsProvider = settingsProvider;
        _onChanged = onChanged;
        _degreesButton = Button(idPrefix + "-angle-degrees").Text(Strings.AngleUnitDegrees).OnClick(() => Select(AngleUnit.Degrees));
        _radiansButton = Button(idPrefix + "-angle-radians").Text(Strings.AngleUnitRadians).OnClick(() => Select(AngleUnit.Radians));
        Element = Setting()
            .Title(Strings.AngleUnitTitle)
            .Description(Strings.AngleUnitDescription)
            .InteractiveElement(Stack().Horizontal().SmallSpacing().WithChildren(_degreesButton, _radiansButton));
        Refresh();
    }

    /// <summary>
    /// Gets the setting to display.
    /// </summary>
    public IUISetting Element { get; }

    /// <summary>
    /// Gets the current unit.
    /// </summary>
    public AngleUnit Current => _settingsProvider.GetSetting(SharedSettings.AngleUnit);

    /// <summary>
    /// Highlights the current unit, after a change made by the other calculator.
    /// </summary>
    public void Refresh()
    {
        bool degrees = Current == AngleUnit.Degrees;
        _ = degrees ? _degreesButton.AccentAppearance() : _degreesButton.NeutralAppearance();
        _ = degrees ? _radiansButton.NeutralAppearance() : _radiansButton.AccentAppearance();
    }

    private void Select(AngleUnit unit)
    {
        if (unit == Current)
        {
            return;
        }

        _settingsProvider.SetSetting(SharedSettings.AngleUnit, unit);
        Refresh();
        _onChanged(unit);
    }
}

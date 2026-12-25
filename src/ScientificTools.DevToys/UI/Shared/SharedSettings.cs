using DevToys.Api;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Utils.Constants;

namespace ScientificTools.UI.Shared;

/// <summary>
/// Settings persisted by DevToys and used by the scientific and the graphing calculators.
/// </summary>
internal static class SharedSettings
{
    /// <summary>Unit of trigonometric functions, shared by both tools.</summary>
    public static readonly SettingDefinition<AngleUnit> AngleUnit = new(AppConstants.SettingKeys.AngleUnit, Models.Calculation.AngleUnit.Radians);

    /// <summary>Layout of the keypad of the scientific calculator.</summary>
    public static readonly SettingDefinition<KeypadStyle> KeypadStyle = new(AppConstants.SettingKeys.KeypadStyle, Models.KeypadStyle.Standard);

    /// <summary>Whether remarkable points are displayed on the graph.</summary>
    public static readonly SettingDefinition<bool> ShowPointsOfInterest = new(AppConstants.SettingKeys.ShowPointsOfInterest, true);

    /// <summary>Whether both axes use the same scale when an equation is plotted, so that circles look round.</summary>
    public static readonly SettingDefinition<bool> EqualScale = new(AppConstants.SettingKeys.EqualScale, true);

    /// <summary>Whether the keypad is displayed below the graph.</summary>
    public static readonly SettingDefinition<bool> ShowGraphKeypad = new(AppConstants.SettingKeys.ShowGraphKeypad, false);
}

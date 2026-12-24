namespace ScientificTools.Models;

/// <summary>
/// Layout of the keypad: places and names of the keys.
/// </summary>
internal enum KeypadStyle
{
    /// <summary>Wide keypad, with an "Inv" key for the inverse functions.</summary>
    Standard,

    /// <summary>Handheld calculator with SHIFT, ALPHA and EXE keys.</summary>
    ShiftAlpha,

    /// <summary>Handheld calculator with 2nd, alpha and enter keys.</summary>
    SecondAlpha,
}

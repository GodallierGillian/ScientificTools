namespace ScientificTools.Models;

/// <summary>
/// Calculator imitated by the keypad: layout, names of the keys and colors.
/// </summary>
internal enum KeypadStyle
{
    /// <summary>Web calculator: wide, with an "Inv" key for the inverse functions.</summary>
    Standard,

    /// <summary>Casio graphing calculators (Graph 35+ family): SHIFT, ALPHA, EXE.</summary>
    Casio,

    /// <summary>Texas Instruments graphing calculators (TI-82 / TI-84 family): 2nd, alpha, enter.</summary>
    TexasInstruments,
}

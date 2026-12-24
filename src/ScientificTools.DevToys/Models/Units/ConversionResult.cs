namespace ScientificTools.Models.Units;

/// <summary>
/// A value converted into one unit.
/// </summary>
/// <param name="Unit">Target unit.</param>
/// <param name="Value">Converted value.</param>
public sealed record ConversionResult(UnitDefinition Unit, NumericValue Value);

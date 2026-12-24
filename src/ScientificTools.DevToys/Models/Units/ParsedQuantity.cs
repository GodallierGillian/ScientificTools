namespace ScientificTools.Models.Units;

/// <summary>
/// Result of parsing a user input such as <c>1.5e6</c>, <c>1 048 576</c> or <c>1.5 GiB</c>.
/// </summary>
/// <param name="Value">The number.</param>
/// <param name="NumberText">The part of the input that holds the number, trimmed (e.g. "1.5").</param>
/// <param name="Unit">The unit written after the number, or null when the input is a bare number.</param>
public sealed record ParsedQuantity(NumericValue Value, string NumberText, UnitDefinition? Unit);

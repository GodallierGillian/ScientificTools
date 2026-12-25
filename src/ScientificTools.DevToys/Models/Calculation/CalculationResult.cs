namespace ScientificTools.Models.Calculation;

/// <summary>
/// Result of the evaluation of one calculator statement.
/// </summary>
/// <param name="Value">The numeric result.</param>
/// <param name="FormattedValue">The result formatted for display (invariant culture, re-parsable).</param>
/// <param name="AssignedVariable">The name of the variable assigned by the statement, if any.</param>
internal sealed record CalculationResult(
    double Value,
    string FormattedValue,
    string? AssignedVariable);

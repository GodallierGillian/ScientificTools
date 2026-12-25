namespace ScientificTools.Models.Calculation;

/// <summary>
/// One committed calculation of the session history.
/// </summary>
/// <param name="Input">The text typed by the user.</param>
/// <param name="Value">The numeric result.</param>
/// <param name="FormattedValue">The result formatted for display and copy.</param>
/// <param name="AssignedVariable">The variable assigned by the statement, if any.</param>
internal sealed record HistoryEntry(
    string Input,
    double Value,
    string FormattedValue,
    string? AssignedVariable);

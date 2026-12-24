namespace ScientificTools.Models.Units;

/// <summary>
/// What the "Copy" buttons put in the clipboard.
/// </summary>
public enum CopyMode
{
    /// <summary>Only the number, e.g. <c>1048576</c>.</summary>
    ValueOnly,

    /// <summary>The number followed by the unit symbol, e.g. <c>1 MiB</c>.</summary>
    ValueWithSymbol,
}

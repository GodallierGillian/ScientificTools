namespace ScientificTools.Models.Graphing;

/// <summary>
/// A remarkable point detected on one curve (or at the intersection of two curves).
/// </summary>
/// <param name="Kind">The category of the point.</param>
/// <param name="X">The abscissa of the point.</param>
/// <param name="Y">The ordinate of the point.</param>
/// <param name="FunctionName">The name of the curve the point belongs to.</param>
/// <param name="OtherFunctionName">For intersections, the name of the second curve; otherwise <see langword="null"/>.</param>
internal sealed record PointOfInterest(
    PointOfInterestKind Kind,
    double X,
    double Y,
    string FunctionName,
    string? OtherFunctionName = null);

namespace ScientificTools.Models.Graphing;

/// <summary>
/// Category of a remarkable point detected on a curve.
/// </summary>
internal enum PointOfInterestKind
{
    /// <summary>A root, where f(x) = 0.</summary>
    Root,

    /// <summary>The y-intercept, where x = 0.</summary>
    YIntercept,

    /// <summary>A local minimum.</summary>
    LocalMinimum,

    /// <summary>A local maximum.</summary>
    LocalMaximum,

    /// <summary>An intersection between two curves.</summary>
    Intersection,
}

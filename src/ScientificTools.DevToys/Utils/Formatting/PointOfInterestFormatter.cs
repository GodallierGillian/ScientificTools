using ScientificTools.Core.Evaluation;
using ScientificTools.Models;
using ScientificTools.Models.Graphing;
using ScientificTools.Resources;

namespace ScientificTools.Utils.Formatting;

/// <summary>
/// Localized descriptions of remarkable points, shared by the graph panel and the command line.
/// </summary>
internal static class PointOfInterestFormatter
{
    /// <summary>
    /// Describes a remarkable point, e.g. "Local maximum (f): (1.5, 2.25)".
    /// </summary>
    /// <param name="point">The point to describe.</param>
    public static string DescribePoint(PointOfInterest point)
    {
        ArgumentNullException.ThrowIfNull(point);

        string functions = point.OtherFunctionName is null ? point.FunctionName : $"{point.FunctionName} ∩ {point.OtherFunctionName}";
        return $"{DescribeKind(point.Kind)} ({functions}): ({NumberFormatter.Format(point.X, 8)}, {NumberFormatter.Format(point.Y, 8)})";
    }

    /// <summary>
    /// Gets the localized name of a kind of remarkable point.
    /// </summary>
    /// <param name="kind">The kind of point.</param>
    public static string DescribeKind(PointOfInterestKind kind) => kind switch
    {
        PointOfInterestKind.Root => Strings.PointRoot,
        PointOfInterestKind.YIntercept => Strings.PointYIntercept,
        PointOfInterestKind.LocalMinimum => Strings.PointMinimum,
        PointOfInterestKind.LocalMaximum => Strings.PointMaximum,
        PointOfInterestKind.Intersection => Strings.PointIntersection,
        _ => kind.ToString(),
    };
}

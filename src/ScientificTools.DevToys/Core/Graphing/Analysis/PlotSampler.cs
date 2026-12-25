using ScientificTools.Models;
using ScientificTools.Models.Graphing;

namespace ScientificTools.Core.Graphing.Analysis;

/// <summary>
/// Samples a curve into polylines, split at undefined values and discontinuities (e.g. the asymptotes of tan(x)).
/// </summary>
internal static class PlotSampler
{
    /// <summary>
    /// Samples a function over the x range of the viewport.
    /// </summary>
    /// <param name="function">The function to sample.</param>
    /// <param name="viewport">The visible region.</param>
    /// <param name="sampleCount">The number of sampling intervals (typically twice the width in pixels).</param>
    /// <returns>The continuous pieces of the curve, in world coordinates.</returns>
    public static IReadOnlyList<IReadOnlyList<(double X, double Y)>> Sample(
        Func<double, double> function,
        Viewport viewport,
        int sampleCount)
    {
        ArgumentNullException.ThrowIfNull(function);
        var segments = new List<IReadOnlyList<(double X, double Y)>>();
        if (!viewport.IsValid || sampleCount < 1)
        {
            return segments;
        }

        // Values far outside the view are clamped, which keeps coordinates small without visible effect.
        double lowerClamp = viewport.YMin - (2 * viewport.Height);
        double upperClamp = viewport.YMax + (2 * viewport.Height);
        double jumpThreshold = viewport.Height;

        var current = new List<(double X, double Y)>();
        double previousY = double.NaN;
        for (int i = 0; i <= sampleCount; i++)
        {
            double x = viewport.XMin + (viewport.Width * i / sampleCount);
            double y = function(x);

            bool breaks = !double.IsFinite(y)
                          || (current.Count > 0 && Math.Abs(y - previousY) > jumpThreshold);
            if (breaks && current.Count > 0)
            {
                if (current.Count > 1)
                {
                    segments.Add(current);
                }

                current = [];
            }

            if (double.IsFinite(y))
            {
                current.Add((x, Math.Clamp(y, lowerClamp, upperClamp)));
                previousY = y;
            }
        }

        if (current.Count > 1)
        {
            segments.Add(current);
        }

        return segments;
    }
}

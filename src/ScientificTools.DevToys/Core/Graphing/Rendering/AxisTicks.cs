namespace ScientificTools.Core.Graphing.Rendering;

/// <summary>
/// Computes "nice" graduations (1, 2 or 5 times a power of ten) for an axis.
/// </summary>
internal static class AxisTicks
{
    /// <summary>
    /// Returns a step close to <paramref name="range"/> / <paramref name="targetCount"/>, rounded to 1, 2 or 5 × 10^k.
    /// </summary>
    /// <param name="range">The visible extent of the axis.</param>
    /// <param name="targetCount">The desired number of graduations.</param>
    public static double NiceStep(double range, double targetCount)
    {
        if (!(range > 0) || !double.IsFinite(range) || !(targetCount > 0))
        {
            return 1;
        }

        double rough = range / targetCount;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        double normalized = rough / magnitude;
        double nice = normalized switch
        {
            < 1.5 => 1,
            < 3 => 2,
            < 7 => 5,
            _ => 10,
        };

        return nice * magnitude;
    }

    /// <summary>
    /// Returns the step of the secondary grid for a given main step (5 subdivisions, 4 for steps of 2 × 10^k).
    /// </summary>
    /// <param name="majorStep">The main step returned by <see cref="NiceStep"/>.</param>
    public static double MinorStep(double majorStep)
    {
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(majorStep)));
        double normalized = Math.Round(majorStep / magnitude);
        return majorStep / (normalized == 2 ? 4 : 5);
    }

    /// <summary>
    /// Enumerates the multiples of <paramref name="step"/> within [<paramref name="min"/>, <paramref name="max"/>].
    /// Values extremely close to zero are snapped to 0.
    /// </summary>
    /// <param name="min">The lower bound.</param>
    /// <param name="max">The upper bound.</param>
    /// <param name="step">The step between graduations.</param>
    public static IEnumerable<double> Values(double min, double max, double step)
    {
        if (!(step > 0) || !(max > min))
        {
            yield break;
        }

        double first = Math.Ceiling(min / step);
        double last = Math.Floor(max / step);
        if (last - first > 10_000)
        {
            yield break; // Degenerate range, avoids flooding the renderer.
        }

        for (double i = first; i <= last; i++)
        {
            double value = i * step;
            yield return Math.Abs(value) < step * 1e-9 ? 0 : value;
        }
    }
}

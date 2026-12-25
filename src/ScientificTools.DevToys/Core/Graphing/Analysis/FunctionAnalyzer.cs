using ScientificTools.Core.Graphing.Compilation;
using ScientificTools.Models;
using ScientificTools.Models.Graphing;
using ScientificTools.Utils.Constants;

namespace ScientificTools.Core.Graphing.Analysis;

/// <summary>
/// Detects remarkable points of curves over the visible range: roots, y-intercept, local extrema and intersections.
/// For equations: crossings with both axes and intersections.
/// </summary>
/// <remarks>
/// The curve is sampled, then each candidate is refined numerically (bisection for roots, golden-section search for
/// extrema). Discontinuities such as the asymptotes of tan(x) or 1/x are rejected by two checks: the jump between
/// consecutive samples must stay below the visible height, and the refined value must remain small.
/// The JavaScript plotter (<c>Assets/Web/plotter.js</c>) implements the same algorithm for live updates.
/// </remarks>
internal static class FunctionAnalyzer
{
    private const int BisectionIterations = 100;
    private const int GoldenSectionIterations = 100;
    private const int NewtonIterations = 30;

    /// <summary>Number of cells, on each axis, of the grid used to intersect two equations.</summary>
    private const int IntersectionGridSize = 200;
    private const double TouchingRootTolerance = 1e-9;
    private static readonly double InverseGoldenRatio = (Math.Sqrt(5) - 1) / 2;

    /// <summary>
    /// Analyzes the visible curves.
    /// </summary>
    /// <param name="functions">The curves; hidden ones are ignored.</param>
    /// <param name="viewport">The visible region: the x range is analyzed, the height defines the discontinuity threshold.</param>
    /// <param name="sampleCount">The number of sampling intervals.</param>
    /// <returns>The remarkable points, grouped by curve.</returns>
    public static IReadOnlyList<PointOfInterest> Analyze(
        IReadOnlyList<CompiledPlotFunction> functions,
        Viewport viewport,
        int sampleCount = AppConstants.AnalysisSampleCount)
    {
        ArgumentNullException.ThrowIfNull(functions);
        if (!viewport.IsValid || sampleCount < 2)
        {
            return [];
        }

        double[] xs = new double[sampleCount + 1];
        double step = viewport.Width / sampleCount;
        for (int i = 0; i <= sampleCount; i++)
        {
            xs[i] = viewport.XMin + (i * step);
        }

        CompiledPlotFunction[] visible = functions.Where(f => f.IsVisible).ToArray();
        double[][] samples = visible.Select(f => xs.Select(f.Evaluate).ToArray()).ToArray();
        double jumpThreshold = viewport.Height;

        var points = new List<PointOfInterest>();
        for (int k = 0; k < visible.Length; k++)
        {
            CompiledPlotFunction function = visible[k];
            double[] ys = samples[k];

            if (function.Implicit is not null)
            {
                points.AddRange(FindAxisCrossings(function, viewport, sampleCount));
                continue;
            }

            // Y-intercept.
            if (viewport.XMin <= 0 && viewport.XMax >= 0)
            {
                double y0 = function.Evaluate(0);
                if (double.IsFinite(y0))
                {
                    points.Add(new PointOfInterest(PointOfInterestKind.YIntercept, 0, y0, function.Name));
                }
            }

            // Roots where the sign changes.
            var roots = FindRoots(function.Evaluate, xs, ys, jumpThreshold)
                .Select(x => new PointOfInterest(PointOfInterestKind.Root, x, 0, function.Name))
                .ToList();

            // Local extrema; an extremum lying on the x axis is also a (touching) root, e.g. x^2 at 0.
            foreach (PointOfInterest extremum in FindExtrema(function, xs, ys, jumpThreshold))
            {
                points.Add(extremum);
                if (Math.Abs(extremum.Y) < TouchingRootTolerance && !roots.Any(r => Math.Abs(r.X - extremum.X) < step))
                {
                    roots.Add(new PointOfInterest(PointOfInterestKind.Root, extremum.X, 0, function.Name));
                }
            }

            points.AddRange(roots);
        }

        // Intersections, for each pair of curves.
        for (int a = 0; a < visible.Length; a++)
        {
            for (int b = a + 1; b < visible.Length; b++)
            {
                CompiledPlotFunction fa = visible[a];
                CompiledPlotFunction fb = visible[b];
                if (fa.Implicit is not null || fb.Implicit is not null)
                {
                    points.AddRange(FindEquationIntersections(fa, fb, viewport, xs)
                        .Select(p => new PointOfInterest(PointOfInterestKind.Intersection, p.X, p.Y, fa.Name, fb.Name)));
                    continue;
                }

                double[] differences = samples[a].Zip(samples[b], (ya, yb) => ya - yb).ToArray();
                double Difference(double x) => fa.Evaluate(x) - fb.Evaluate(x);

                foreach (double x in FindRoots(Difference, xs, differences, jumpThreshold))
                {
                    points.Add(new PointOfInterest(PointOfInterestKind.Intersection, x, fa.Evaluate(x), fa.Name, fb.Name));
                }
            }
        }

        return points;
    }

    /// <summary>
    /// Finds where the curve of an equation crosses the x axis (roots) and the y axis.
    /// </summary>
    private static IEnumerable<PointOfInterest> FindAxisCrossings(CompiledPlotFunction function, Viewport viewport, int sampleCount)
    {
        Func<double, double, double> f = function.Implicit!;
        if (viewport.YMin <= 0 && viewport.YMax >= 0)
        {
            foreach (double x in FindZeros(x => f(x, 0), viewport.XMin, viewport.XMax, sampleCount))
            {
                yield return new PointOfInterest(PointOfInterestKind.Root, x, 0, function.Name);
            }
        }

        if (viewport.XMin <= 0 && viewport.XMax >= 0)
        {
            foreach (double y in FindZeros(y => f(0, y), viewport.YMin, viewport.YMax, sampleCount))
            {
                yield return new PointOfInterest(PointOfInterestKind.YIntercept, 0, y, function.Name);
            }
        }
    }

    /// <summary>
    /// Samples a function over a range and finds its zeros.
    /// </summary>
    private static List<double> FindZeros(Func<double, double> f, double min, double max, int sampleCount)
    {
        double[] ts = Enumerable.Range(0, sampleCount + 1).Select(i => min + ((max - min) * i / sampleCount)).ToArray();

        // The values of an equation have no relation with the height of the view: only the refined value rejects the poles.
        return FindRoots(f, ts, ts.Select(f).ToArray(), double.PositiveInfinity);
    }

    /// <summary>
    /// Finds the intersections of two curves when at least one of them is an equation.
    /// </summary>
    private static IEnumerable<(double X, double Y)> FindEquationIntersections(
        CompiledPlotFunction a,
        CompiledPlotFunction b,
        Viewport viewport,
        double[] xs)
    {
        if (a.Implicit is null || b.Implicit is null)
        {
            // y = f(x) turns the equation F(x, y) = 0 into F(x, f(x)) = 0.
            Func<double, double, double> equation = (a.Implicit ?? b.Implicit)!;
            Func<double, double> function = a.Implicit is null ? a.Evaluate : b.Evaluate;
            double Substituted(double x) => equation(x, function(x));
            return FindRoots(Substituted, xs, xs.Select(Substituted).ToArray(), double.PositiveInfinity)
                .Select(x => (x, function(x)))
                .ToList();
        }

        // Two equations: follow the first curve and look for the sign changes of the second one.
        var points = new List<(double X, double Y)>();
        double cellWidth = viewport.Width / IntersectionGridSize;
        double cellHeight = viewport.Height / IntersectionGridSize;
        foreach (IReadOnlyList<(double X, double Y)> line in ImplicitCurveTracer.Trace(a.Implicit, viewport, IntersectionGridSize, IntersectionGridSize))
        {
            for (int i = 1; i < line.Count && points.Count < AppConstants.MaxPointsPerCategory; i++)
            {
                double v0 = b.Implicit(line[i - 1].X, line[i - 1].Y);
                double v1 = b.Implicit(line[i].X, line[i].Y);
                if (!double.IsFinite(v0) || !double.IsFinite(v1) || v0 >= 0 == v1 >= 0)
                {
                    continue;
                }

                if (SolveNear(a.Implicit, b.Implicit, line[i], cellWidth, cellHeight) is { } point
                    && !points.Any(p => Math.Abs(p.X - point.X) < cellWidth / 10 && Math.Abs(p.Y - point.Y) < cellHeight / 10))
                {
                    points.Add(point);
                }
            }
        }

        return points;
    }

    /// <summary>
    /// Solves a(x, y) = b(x, y) = 0 with Newton's method, or returns <see langword="null"/> when it leaves the neighborhood
    /// of the starting point (e.g. at a pole).
    /// </summary>
    private static (double X, double Y)? SolveNear(
        Func<double, double, double> a,
        Func<double, double, double> b,
        (double X, double Y) start,
        double cellWidth,
        double cellHeight)
    {
        (double x, double y) = start;
        double hx = cellWidth * 1e-4;
        double hy = cellHeight * 1e-4;
        for (int i = 0; i < NewtonIterations; i++)
        {
            double va = a(x, y);
            double vb = b(x, y);
            double ax = (a(x + hx, y) - a(x - hx, y)) / (2 * hx);
            double ay = (a(x, y + hy) - a(x, y - hy)) / (2 * hy);
            double bx = (b(x + hx, y) - b(x - hx, y)) / (2 * hx);
            double by = (b(x, y + hy) - b(x, y - hy)) / (2 * hy);
            double determinant = (ax * by) - (ay * bx);
            double dx = ((ay * vb) - (by * va)) / determinant;
            double dy = ((bx * va) - (ax * vb)) / determinant;
            x += dx;
            y += dy;

            // Negated, so that NaN is rejected too.
            if (!(Math.Abs(x - start.X) <= 3 * cellWidth && Math.Abs(y - start.Y) <= 3 * cellHeight))
            {
                return null;
            }

            if (Math.Abs(dx) < cellWidth * 1e-9 && Math.Abs(dy) < cellHeight * 1e-9)
            {
                return (x, y);
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the abscissas where a sampled function crosses zero.
    /// </summary>
    /// <param name="f">The function.</param>
    /// <param name="xs">The sample abscissas.</param>
    /// <param name="ys">The sample values.</param>
    /// <param name="jumpThreshold">Maximum difference between two consecutive samples of a continuous curve.</param>
    /// <returns>The refined roots, in increasing order.</returns>
    internal static List<double> FindRoots(Func<double, double> f, double[] xs, double[] ys, double jumpThreshold)
    {
        var roots = new List<double>();

        // A function that is zero almost everywhere (e.g. f - f) has no meaningful isolated roots.
        if (ys.Count(y => y == 0) > ys.Length / 10)
        {
            return roots;
        }

        double minimumGap = (xs[^1] - xs[0]) / (xs.Length - 1) / 2;
        void AddRoot(double x)
        {
            if (roots.Count < AppConstants.MaxPointsPerCategory && (roots.Count == 0 || x - roots[^1] > minimumGap))
            {
                roots.Add(x);
            }
        }

        for (int i = 0; i < xs.Length - 1; i++)
        {
            double y0 = ys[i];
            double y1 = ys[i + 1];
            if (!double.IsFinite(y0) || !double.IsFinite(y1))
            {
                continue;
            }

            if (y0 == 0)
            {
                AddRoot(xs[i]);
                continue;
            }

            if (y1 == 0 || Math.Sign(y0) == Math.Sign(y1) || Math.Abs(y1 - y0) > jumpThreshold)
            {
                continue; // y1 == 0 is handled at the next iteration.
            }

            double root = Bisect(f, xs[i], xs[i + 1], y0);
            double value = f(root);

            // At a discontinuity, bisection converges to the pole where |f| is large: reject it.
            if (double.IsFinite(value) && Math.Abs(value) <= Math.Max(Math.Abs(y0), Math.Abs(y1)))
            {
                AddRoot(root);
            }
        }

        if (ys.Length > 0 && ys[^1] == 0)
        {
            AddRoot(xs[^1]);
        }

        return roots;
    }

    /// <summary>
    /// Finds the local minima and maxima of a sampled curve.
    /// </summary>
    private static IEnumerable<PointOfInterest> FindExtrema(CompiledPlotFunction function, double[] xs, double[] ys, double jumpThreshold)
    {
        int minimumCount = 0;
        int maximumCount = 0;
        for (int i = 1; i < xs.Length - 1; i++)
        {
            double previous = ys[i - 1];
            double current = ys[i];
            double next = ys[i + 1];
            if (!double.IsFinite(previous) || !double.IsFinite(current) || !double.IsFinite(next))
            {
                continue;
            }

            double before = current - previous;
            double after = next - current;
            if (Math.Abs(before) > jumpThreshold || Math.Abs(after) > jumpThreshold)
            {
                continue; // Probably a discontinuity.
            }

            bool isMaximum = before > 0 && after < 0;
            bool isMinimum = before < 0 && after > 0;
            if (isMaximum && maximumCount < AppConstants.MaxPointsPerCategory)
            {
                double x = GoldenSection(function.Evaluate, xs[i - 1], xs[i + 1], findMaximum: true);
                double y = function.Evaluate(x);
                if (double.IsFinite(y))
                {
                    maximumCount++;
                    yield return new PointOfInterest(PointOfInterestKind.LocalMaximum, x, y, function.Name);
                }
            }
            else if (isMinimum && minimumCount < AppConstants.MaxPointsPerCategory)
            {
                double x = GoldenSection(function.Evaluate, xs[i - 1], xs[i + 1], findMaximum: false);
                double y = function.Evaluate(x);
                if (double.IsFinite(y))
                {
                    minimumCount++;
                    yield return new PointOfInterest(PointOfInterestKind.LocalMinimum, x, y, function.Name);
                }
            }
        }
    }

    /// <summary>
    /// Refines a sign change of <paramref name="f"/> in [<paramref name="a"/>, <paramref name="b"/>] by bisection.
    /// </summary>
    internal static double Bisect(Func<double, double> f, double a, double b, double fa)
    {
        for (int i = 0; i < BisectionIterations; i++)
        {
            double middle = (a + b) / 2;
            if (middle <= a || middle >= b)
            {
                break; // Machine precision reached.
            }

            double fm = f(middle);
            if (fm == 0)
            {
                return middle;
            }

            if (Math.Sign(fm) == Math.Sign(fa))
            {
                a = middle;
                fa = fm;
            }
            else
            {
                b = middle;
            }
        }

        return (a + b) / 2;
    }

    /// <summary>
    /// Locates the extremum of a unimodal function in [<paramref name="a"/>, <paramref name="b"/>] by golden-section search.
    /// </summary>
    internal static double GoldenSection(Func<double, double> f, double a, double b, bool findMaximum)
    {
        double initialWidth = b - a;
        double sign = findMaximum ? -1 : 1; // Minimizes sign * f.
        double c = b - (InverseGoldenRatio * (b - a));
        double d = a + (InverseGoldenRatio * (b - a));
        double fc = sign * f(c);
        double fd = sign * f(d);
        for (int i = 0; i < GoldenSectionIterations && Math.Abs(b - a) > 1e-15 * Math.Max(1, Math.Abs(a)); i++)
        {
            if (fc < fd)
            {
                b = d;
                d = c;
                fd = fc;
                c = b - (InverseGoldenRatio * (b - a));
                fc = sign * f(c);
            }
            else
            {
                a = c;
                c = d;
                fc = fd;
                d = a + (InverseGoldenRatio * (b - a));
                fd = sign * f(d);
            }
        }

        // At the origin, the search ends on a value such as 2.6e-16.
        double extremum = (a + b) / 2;
        return Math.Abs(extremum) < 1e-12 * initialWidth ? 0 : extremum;
    }
}

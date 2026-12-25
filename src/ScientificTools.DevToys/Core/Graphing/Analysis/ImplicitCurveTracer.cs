using ScientificTools.Models;
using ScientificTools.Models.Graphing;

namespace ScientificTools.Core.Graphing.Analysis;

/// <summary>
/// Traces the curve of an equation, written F(x, y) = 0, with the marching squares algorithm.
/// </summary>
/// <remarks>
/// F is sampled on a grid. Wherever its sign changes along an edge, the crossing is refined by bisection, then the
/// crossings of each cell are joined and chained into polylines.
/// The JavaScript plotter (<c>Assets/Web/plotter.js</c>) implements the same algorithm for live updates.
/// </remarks>
internal static class ImplicitCurveTracer
{
    private const int RefinementIterations = 20;

    /// <summary>
    /// Traces the curve over the viewport.
    /// </summary>
    /// <param name="f">The function F, zero on the curve.</param>
    /// <param name="viewport">The visible region.</param>
    /// <param name="columns">The number of cells of the grid, horizontally.</param>
    /// <param name="rows">The number of cells of the grid, vertically.</param>
    /// <returns>The continuous pieces of the curve, in world coordinates. The first point of a closed one is repeated at its end.</returns>
    public static IReadOnlyList<IReadOnlyList<(double X, double Y)>> Trace(
        Func<double, double, double> f,
        Viewport viewport,
        int columns,
        int rows)
    {
        ArgumentNullException.ThrowIfNull(f);
        if (!viewport.IsValid || columns < 1 || rows < 1)
        {
            return [];
        }

        int stride = columns + 1;
        double X(int i) => viewport.XMin + (viewport.Width * i / columns);
        double Y(int j) => viewport.YMin + (viewport.Height * j / rows);

        double[] values = new double[stride * (rows + 1)];
        for (int j = 0; j <= rows; j++)
        {
            for (int i = 0; i <= columns; i++)
            {
                values[(j * stride) + i] = f(X(i), Y(j));
            }
        }

        // Crossings by edge. An edge is identified by its first node: 2n when horizontal, 2n + 1 when vertical.
        var crossings = new Dictionary<int, (double X, double Y)>();
        var neighbors = new Dictionary<int, List<int>>();
        for (int j = 0; j <= rows; j++)
        {
            for (int i = 0; i <= columns; i++)
            {
                int node = (j * stride) + i;
                if (i < columns && FindCrossing(x => f(x, Y(j)), X(i), X(i + 1), values[node], values[node + 1]) is double crossingX)
                {
                    crossings[2 * node] = (crossingX, Y(j));
                }

                if (j < rows && FindCrossing(y => f(X(i), y), Y(j), Y(j + 1), values[node], values[node + stride]) is double crossingY)
                {
                    crossings[(2 * node) + 1] = (X(i), crossingY);
                }
            }
        }

        void Join(int a, int b)
        {
            (neighbors.TryGetValue(a, out List<int>? ofA) ? ofA : neighbors[a] = []).Add(b);
            (neighbors.TryGetValue(b, out List<int>? ofB) ? ofB : neighbors[b] = []).Add(a);
        }

        for (int j = 0; j < rows; j++)
        {
            for (int i = 0; i < columns; i++)
            {
                int node = (j * stride) + i;
                int[] edges = [2 * node, (2 * (node + 1)) + 1, 2 * (node + stride), (2 * node) + 1]; // Bottom, right, top, left.
                int[] crossed = edges.Where(crossings.ContainsKey).ToArray();
                if (crossed.Length == 2)
                {
                    Join(crossed[0], crossed[1]);
                }
                else if (crossed.Length == 4)
                {
                    // Two branches in the same cell: the center tells which corners belong together.
                    bool center = IsPositive(f((X(i) + X(i + 1)) / 2, (Y(j) + Y(j + 1)) / 2));
                    bool sameAsBottomLeft = center == IsPositive(values[node]);
                    Join(edges[0], edges[sameAsBottomLeft ? 1 : 3]);
                    Join(edges[2], edges[sameAsBottomLeft ? 3 : 1]);
                }
            }
        }

        return Chain(crossings, neighbors);
    }

    /// <summary>
    /// Gets the side of the curve a value is on. Zero counts as positive, so that a curve going through the nodes is found once.
    /// </summary>
    private static bool IsPositive(double value) => value >= 0;

    /// <summary>
    /// Locates the sign change of a function between two nodes, or returns <see langword="null"/>.
    /// </summary>
    private static double? FindCrossing(Func<double, double> f, double a, double b, double fa, double fb)
    {
        if (!double.IsFinite(fa) || !double.IsFinite(fb) || IsPositive(fa) == IsPositive(fb))
        {
            return null;
        }

        double limit = Math.Max(Math.Abs(fa), Math.Abs(fb));
        bool startsPositive = IsPositive(fa);
        for (int i = 0; i < RefinementIterations; i++)
        {
            double middle = (a + b) / 2;
            if (IsPositive(f(middle)) == startsPositive)
            {
                a = middle;
            }
            else
            {
                b = middle;
            }
        }

        // The sign also changes at a pole, e.g. 1 / x, where the function grows instead of vanishing.
        double root = (a + b) / 2;
        double value = f(root);
        return double.IsFinite(value) && Math.Abs(value) <= limit ? root : null;
    }

    /// <summary>
    /// Joins the crossings into polylines: open ones first, from one of their ends, then the closed ones.
    /// </summary>
    private static List<IReadOnlyList<(double X, double Y)>> Chain(
        Dictionary<int, (double X, double Y)> crossings,
        Dictionary<int, List<int>> neighbors)
    {
        var polylines = new List<IReadOnlyList<(double X, double Y)>>();
        var visited = new HashSet<int>();
        foreach (int start in neighbors.Keys.OrderBy(edge => neighbors[edge].Count))
        {
            if (!visited.Add(start))
            {
                continue;
            }

            var points = new List<(double X, double Y)> { crossings[start] };
            int current = start;
            while (true)
            {
                int next = neighbors[current].FindIndex(edge => !visited.Contains(edge));
                if (next < 0)
                {
                    break;
                }

                current = neighbors[current][next];
                visited.Add(current);
                points.Add(crossings[current]);
            }

            if (points.Count > 2 && neighbors[current].Contains(start))
            {
                points.Add(points[0]);
            }

            polylines.Add(points);
        }

        return polylines;
    }
}

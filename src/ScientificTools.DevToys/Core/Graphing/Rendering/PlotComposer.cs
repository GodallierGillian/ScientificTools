using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Graphing.Analysis;
using ScientificTools.Core.Graphing.Compilation;
using ScientificTools.Models;
using ScientificTools.Models.Graphing;
using ScientificTools.Utils.Constants;

namespace ScientificTools.Core.Graphing.Rendering;

/// <summary>
/// Draws a <see cref="PlotScene"/> (grid, axes, graduations, curves, remarkable points and legend) on any
/// <see cref="IPlotSurface"/>, so that SVG and PNG exports share the exact same layout.
/// </summary>
internal static class PlotComposer
{
    private const double TargetMajorSpacing = 90;
    private const double PointRadius = 4.5;
    private const int MaxLabeledPoints = 12;
    private const double Margin = 6;

    /// <summary>
    /// Draws the scene.
    /// </summary>
    /// <param name="surface">The drawing target.</param>
    /// <param name="scene">The scene to draw.</param>
    public static void Compose(IPlotSurface surface, PlotScene scene)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(scene);

        Viewport view = scene.Viewport;
        PlotTheme theme = scene.Theme;
        surface.FillRectangle(0, 0, surface.Width, surface.Height, theme.Background);
        if (!view.IsValid)
        {
            return;
        }

        double ToPixelX(double x) => (x - view.XMin) / view.Width * surface.Width;
        double ToPixelY(double y) => (view.YMax - y) / view.Height * surface.Height;

        double majorX = AxisTicks.NiceStep(view.Width, surface.Width / TargetMajorSpacing);
        double majorY = AxisTicks.NiceStep(view.Height, surface.Height / TargetMajorSpacing);

        DrawGrid(surface, view, theme, majorX, majorY, ToPixelX, ToPixelY);
        DrawAxes(surface, view, theme, majorX, majorY, ToPixelX, ToPixelY);
        DrawCurves(surface, scene, ToPixelX, ToPixelY);
        DrawPoints(surface, scene, ToPixelX, ToPixelY);
        DrawLegend(surface, scene);
    }

    /// <summary>
    /// Draws the secondary then the main grid lines.
    /// </summary>
    private static void DrawGrid(
        IPlotSurface surface,
        Viewport view,
        PlotTheme theme,
        double majorX,
        double majorY,
        Func<double, double> toPixelX,
        Func<double, double> toPixelY)
    {
        foreach (double x in AxisTicks.Values(view.XMin, view.XMax, AxisTicks.MinorStep(majorX)))
        {
            surface.DrawLine(toPixelX(x), 0, toPixelX(x), surface.Height, theme.MinorGrid, 1);
        }

        foreach (double y in AxisTicks.Values(view.YMin, view.YMax, AxisTicks.MinorStep(majorY)))
        {
            surface.DrawLine(0, toPixelY(y), surface.Width, toPixelY(y), theme.MinorGrid, 1);
        }

        foreach (double x in AxisTicks.Values(view.XMin, view.XMax, majorX))
        {
            surface.DrawLine(toPixelX(x), 0, toPixelX(x), surface.Height, theme.MajorGrid, 1);
        }

        foreach (double y in AxisTicks.Values(view.YMin, view.YMax, majorY))
        {
            surface.DrawLine(0, toPixelY(y), surface.Width, toPixelY(y), theme.MajorGrid, 1);
        }
    }

    /// <summary>
    /// Draws the axes and their graduation labels. When an axis is out of view, labels stick to the nearest edge.
    /// </summary>
    private static void DrawAxes(
        IPlotSurface surface,
        Viewport view,
        PlotTheme theme,
        double majorX,
        double majorY,
        Func<double, double> toPixelX,
        Func<double, double> toPixelY)
    {
        double axisY = toPixelY(0);
        double axisX = toPixelX(0);
        if (axisY >= 0 && axisY <= surface.Height)
        {
            surface.DrawLine(0, axisY, surface.Width, axisY, theme.Axis, 1.5);
        }

        if (axisX >= 0 && axisX <= surface.Width)
        {
            surface.DrawLine(axisX, 0, axisX, surface.Height, theme.Axis, 1.5);
        }

        // Graduations of the x axis, below the axis.
        double labelTop = Math.Clamp(axisY + 4, 2, surface.Height - surface.TextHeight - 2);
        foreach (double x in AxisTicks.Values(view.XMin, view.XMax, majorX))
        {
            if (x == 0)
            {
                continue;
            }

            surface.DrawText(toPixelX(x), labelTop, NumberFormatter.Format(x, 10), theme.Text, TextAlignment.Middle);
        }

        // Graduations of the y axis, left of the axis.
        double labelRight = Math.Clamp(axisX - 5, 2 + surface.MeasureText("-0000"), surface.Width - 2);
        foreach (double y in AxisTicks.Values(view.YMin, view.YMax, majorY))
        {
            if (y == 0)
            {
                continue;
            }

            surface.DrawText(labelRight, toPixelY(y) - (surface.TextHeight / 2), NumberFormatter.Format(y, 10), theme.Text, TextAlignment.End);
        }

        if (axisX >= 0 && axisX <= surface.Width && axisY >= 0 && axisY <= surface.Height)
        {
            surface.DrawText(axisX - 5, axisY + 4, "0", theme.Text, TextAlignment.End);
        }
    }

    /// <summary>
    /// Draws every visible curve.
    /// </summary>
    private static void DrawCurves(IPlotSurface surface, PlotScene scene, Func<double, double> toPixelX, Func<double, double> toPixelY)
    {
        int sampleCount = surface.Width * 2;
        foreach (CompiledPlotFunction function in scene.Functions.Where(f => f.IsVisible))
        {
            IReadOnlyList<IReadOnlyList<(double X, double Y)>> segments = function.Implicit is null
                ? PlotSampler.Sample(function.Evaluate, scene.Viewport, sampleCount)
                : ImplicitCurveTracer.Trace(
                    function.Implicit,
                    scene.Viewport,
                    surface.Width / AppConstants.ImplicitCellSize,
                    surface.Height / AppConstants.ImplicitCellSize);
            foreach (IReadOnlyList<(double X, double Y)> segment in segments)
            {
                var pixels = segment.Select(p => (toPixelX(p.X), toPixelY(p.Y))).ToList();
                surface.DrawPolyline(pixels, function.Color, function.Thickness);
            }
        }
    }

    /// <summary>
    /// Highlights the remarkable points: hollow markers for roots and y-intercepts, filled markers for extrema
    /// and intersections. Coordinates are written next to the markers when there are only a few of them.
    /// </summary>
    private static void DrawPoints(IPlotSurface surface, PlotScene scene, Func<double, double> toPixelX, Func<double, double> toPixelY)
    {
        Viewport view = scene.Viewport;
        var visiblePoints = scene.Points
            .Where(p => p.X >= view.XMin && p.X <= view.XMax && p.Y >= view.YMin && p.Y <= view.YMax)
            .ToList();
        var colors = scene.Functions
            .GroupBy(f => f.Name, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Color, StringComparer.Ordinal);
        bool writeLabels = visiblePoints.Count <= MaxLabeledPoints;

        foreach (PointOfInterest point in visiblePoints)
        {
            double px = toPixelX(point.X);
            double py = toPixelY(point.Y);
            string color = colors.GetValueOrDefault(point.FunctionName, scene.Theme.Axis);
            string? tooltip = scene.DescribePoint?.Invoke(point);

            switch (point.Kind)
            {
                case PointOfInterestKind.Root:
                case PointOfInterestKind.YIntercept:
                    surface.DrawCircle(px, py, PointRadius, scene.Theme.Background, color, 2, tooltip);
                    break;
                case PointOfInterestKind.Intersection:
                    surface.DrawCircle(px, py, PointRadius, scene.Theme.Text, scene.Theme.Background, 1.5, tooltip);
                    break;
                default:
                    surface.DrawCircle(px, py, PointRadius, color, scene.Theme.Background, 1.5, tooltip);
                    break;
            }

            if (writeLabels)
            {
                string label = $"({NumberFormatter.Format(point.X, 4)}, {NumberFormatter.Format(point.Y, 4)})";
                surface.DrawText(px + 7, py - surface.TextHeight - 3, label, scene.Theme.Text);
            }
        }
    }

    /// <summary>
    /// Draws the legend box in the top-left corner: one colored line and label per visible curve.
    /// </summary>
    private static void DrawLegend(IPlotSurface surface, PlotScene scene)
    {
        var entries = scene.Functions.Where(f => f.IsVisible).ToList();
        if (entries.Count == 0)
        {
            return;
        }

        const double swatchWidth = 22;
        double lineHeight = surface.TextHeight + 6;
        double width = entries.Max(f => surface.MeasureText(f.Label)) + swatchWidth + (3 * Margin);
        double height = (entries.Count * lineHeight) + Margin;
        double left = Margin * 2;
        double top = Margin * 2;

        surface.FillRectangle(left, top, width, height, scene.Theme.Background, 0.9);
        surface.StrokeRectangle(left, top, width, height, scene.Theme.MajorGrid, 1);
        for (int i = 0; i < entries.Count; i++)
        {
            double rowTop = top + Margin + (i * lineHeight);
            double middle = rowTop + (surface.TextHeight / 2);
            surface.DrawLine(left + Margin, middle, left + Margin + swatchWidth, middle, entries[i].Color, 3);
            surface.DrawText(left + (2 * Margin) + swatchWidth, rowTop, entries[i].Label, scene.Theme.Text);
        }
    }
}

namespace ScientificTools.Models.Graphing;

/// <summary>
/// Visible region of the graph, in world coordinates.
/// </summary>
/// <param name="XMin">Left bound.</param>
/// <param name="XMax">Right bound.</param>
/// <param name="YMin">Bottom bound.</param>
/// <param name="YMax">Top bound.</param>
internal readonly record struct Viewport(double XMin, double XMax, double YMin, double YMax)
{
    /// <summary>
    /// The default view: [-10, 10] on both axes.
    /// </summary>
    public static Viewport Default { get; } = new(-10, 10, -10, 10);

    /// <summary>
    /// Gets the horizontal extent of the view.
    /// </summary>
    public double Width => XMax - XMin;

    /// <summary>
    /// Gets the vertical extent of the view.
    /// </summary>
    public double Height => YMax - YMin;

    /// <summary>
    /// Gets whether all bounds are finite and each minimum is strictly lower than its maximum.
    /// </summary>
    public bool IsValid =>
        double.IsFinite(XMin) && double.IsFinite(XMax) && double.IsFinite(YMin) && double.IsFinite(YMax)
        && XMax > XMin && YMax > YMin;

    /// <summary>
    /// Returns a view scaled around its center.
    /// </summary>
    /// <param name="factor">Values lower than 1 zoom in, values greater than 1 zoom out.</param>
    public Viewport Zoom(double factor)
    {
        double cx = (XMin + XMax) / 2;
        double cy = (YMin + YMax) / 2;
        double halfWidth = Width / 2 * factor;
        double halfHeight = Height / 2 * factor;
        return new Viewport(cx - halfWidth, cx + halfWidth, cy - halfHeight, cy + halfHeight);
    }

    /// <summary>
    /// Returns the smallest view around this one where both axes have the same scale, so that circles look round.
    /// </summary>
    /// <param name="width">The width of the drawing, in pixels.</param>
    /// <param name="height">The height of the drawing, in pixels.</param>
    public Viewport FitScale(double width, double height)
    {
        double unitsPerPixel = Math.Max(Width / width, Height / height);
        double cx = (XMin + XMax) / 2;
        double cy = (YMin + YMax) / 2;
        double halfWidth = unitsPerPixel * width / 2;
        double halfHeight = unitsPerPixel * height / 2;
        return new Viewport(cx - halfWidth, cx + halfWidth, cy - halfHeight, cy + halfHeight);
    }

    /// <summary>
    /// Returns a view translated by a fraction of its size.
    /// </summary>
    /// <param name="horizontalFraction">Horizontal shift, as a fraction of the width (positive moves right).</param>
    /// <param name="verticalFraction">Vertical shift, as a fraction of the height (positive moves up).</param>
    public Viewport Pan(double horizontalFraction, double verticalFraction)
    {
        double dx = Width * horizontalFraction;
        double dy = Height * verticalFraction;
        return new Viewport(XMin + dx, XMax + dx, YMin + dy, YMax + dy);
    }
}

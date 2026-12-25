namespace ScientificTools.Core.Graphing.Rendering;

/// <summary>
/// Horizontal alignment of a text relative to its anchor point.
/// </summary>
internal enum TextAlignment
{
    /// <summary>The anchor is the left edge of the text.</summary>
    Start,

    /// <summary>The anchor is the horizontal center of the text.</summary>
    Middle,

    /// <summary>The anchor is the right edge of the text.</summary>
    End,
}

/// <summary>
/// A drawing target (SVG document, raster image...) used by <see cref="PlotComposer"/>.
/// Coordinates are in pixels, with the origin at the top-left corner.
/// </summary>
internal interface IPlotSurface
{
    /// <summary>Gets the width of the surface, in pixels.</summary>
    int Width { get; }

    /// <summary>Gets the height of the surface, in pixels.</summary>
    int Height { get; }

    /// <summary>Gets the height of a line of text, in pixels.</summary>
    double TextHeight { get; }

    /// <summary>
    /// Estimates the width of a text, in pixels.
    /// </summary>
    /// <param name="text">The text to measure.</param>
    double MeasureText(string text);

    /// <summary>
    /// Fills a rectangle.
    /// </summary>
    void FillRectangle(double x, double y, double width, double height, string color, double opacity = 1);

    /// <summary>
    /// Draws the outline of a rectangle.
    /// </summary>
    void StrokeRectangle(double x, double y, double width, double height, string color, double thickness);

    /// <summary>
    /// Draws a straight line.
    /// </summary>
    void DrawLine(double x1, double y1, double x2, double y2, string color, double thickness);

    /// <summary>
    /// Draws connected line segments.
    /// </summary>
    void DrawPolyline(IReadOnlyList<(double X, double Y)> points, string color, double thickness);

    /// <summary>
    /// Draws a circle.
    /// </summary>
    /// <param name="centerX">Horizontal center.</param>
    /// <param name="centerY">Vertical center.</param>
    /// <param name="radius">Radius.</param>
    /// <param name="fill">Fill color, or <see langword="null"/> for none.</param>
    /// <param name="stroke">Outline color, or <see langword="null"/> for none.</param>
    /// <param name="strokeThickness">Outline thickness.</param>
    /// <param name="tooltip">Optional description (rendered as an SVG title).</param>
    void DrawCircle(double centerX, double centerY, double radius, string? fill, string? stroke, double strokeThickness, string? tooltip = null);

    /// <summary>
    /// Draws a single line of text.
    /// </summary>
    /// <param name="x">Horizontal anchor.</param>
    /// <param name="top">Top of the text line.</param>
    /// <param name="text">The text.</param>
    /// <param name="color">The text color.</param>
    /// <param name="alignment">The horizontal alignment relative to <paramref name="x"/>.</param>
    void DrawText(double x, double top, string text, string color, TextAlignment alignment = TextAlignment.Start);
}

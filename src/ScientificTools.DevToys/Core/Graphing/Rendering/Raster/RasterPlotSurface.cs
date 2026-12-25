using System.Globalization;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace ScientificTools.Core.Graphing.Rendering.Raster;

/// <summary>
/// An <see cref="IPlotSurface"/> rasterizing shapes into an RGBA pixel buffer, with anti-aliasing.
/// </summary>
/// <remarks>
/// Only SixLabors.ImageSharp (provided by DevToys) is used, to encode the final image: shapes are rasterized here
/// with a distance-based coverage, which avoids shipping an additional drawing library in the extension package.
/// </remarks>
internal sealed class RasterPlotSurface : IPlotSurface
{
    private const int FontScale = 2;

    private readonly Rgba32[] _pixels;

    // Coverage mask (0..1) of the shape being drawn; composited once so overlapping segments do not darken joints.
    private readonly float[] _coverage;
    private int _dirtyMinX;
    private int _dirtyMinY;
    private int _dirtyMaxX;
    private int _dirtyMaxY;

    /// <summary>
    /// Initializes a new instance of the <see cref="RasterPlotSurface"/> class.
    /// </summary>
    /// <param name="width">The width of the image, in pixels.</param>
    /// <param name="height">The height of the image, in pixels.</param>
    public RasterPlotSurface(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
        _pixels = new Rgba32[width * height];
        _coverage = new float[width * height];
        ResetDirtyArea();
    }

    /// <inheritdoc/>
    public int Width { get; }

    /// <inheritdoc/>
    public int Height { get; }

    /// <inheritdoc/>
    public double TextHeight => BitmapFont.GlyphHeight * FontScale;

    /// <inheritdoc/>
    public double MeasureText(string text)
        => string.IsNullOrEmpty(text) ? 0 : (text.Length * BitmapFont.Advance * FontScale) - FontScale;

    /// <inheritdoc/>
    public void FillRectangle(double x, double y, double width, double height, string color, double opacity = 1)
    {
        Rgba32 rgba = ParseColor(color);
        int x0 = Math.Max(0, (int)Math.Round(x));
        int y0 = Math.Max(0, (int)Math.Round(y));
        int x1 = Math.Min(Width, (int)Math.Round(x + width));
        int y1 = Math.Min(Height, (int)Math.Round(y + height));
        for (int py = y0; py < y1; py++)
        {
            for (int px = x0; px < x1; px++)
            {
                Blend(px, py, rgba, (float)opacity);
            }
        }
    }

    /// <inheritdoc/>
    public void StrokeRectangle(double x, double y, double width, double height, string color, double thickness)
    {
        DrawPolyline([(x, y), (x + width, y), (x + width, y + height), (x, y + height), (x, y)], color, thickness);
    }

    /// <inheritdoc/>
    public void DrawLine(double x1, double y1, double x2, double y2, string color, double thickness)
        => DrawPolyline([(x1, y1), (x2, y2)], color, thickness);

    /// <inheritdoc/>
    public void DrawPolyline(IReadOnlyList<(double X, double Y)> points, string color, double thickness)
    {
        if (points.Count < 2)
        {
            return;
        }

        for (int i = 0; i < points.Count - 1; i++)
        {
            AccumulateSegment(points[i].X, points[i].Y, points[i + 1].X, points[i + 1].Y, thickness / 2);
        }

        CompositeCoverage(ParseColor(color));
    }

    /// <inheritdoc/>
    public void DrawCircle(double centerX, double centerY, double radius, string? fill, string? stroke, double strokeThickness, string? tooltip = null)
    {
        if (fill is not null)
        {
            AccumulateCircle(centerX, centerY, radius, ring: false, 0);
            CompositeCoverage(ParseColor(fill));
        }

        if (stroke is not null && strokeThickness > 0)
        {
            AccumulateCircle(centerX, centerY, radius, ring: true, strokeThickness / 2);
            CompositeCoverage(ParseColor(stroke));
        }
    }

    /// <inheritdoc/>
    public void DrawText(double x, double top, string text, string color, TextAlignment alignment = TextAlignment.Start)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        double width = MeasureText(text);
        double left = alignment switch
        {
            TextAlignment.Middle => x - (width / 2),
            TextAlignment.End => x - width,
            _ => x,
        };

        Rgba32 rgba = ParseColor(color);
        int originX = (int)Math.Round(left);
        int originY = (int)Math.Round(top);
        for (int c = 0; c < text.Length; c++)
        {
            int glyphLeft = originX + (c * BitmapFont.Advance * FontScale);
            for (int column = 0; column < BitmapFont.GlyphWidth; column++)
            {
                for (int row = 0; row < BitmapFont.GlyphHeight; row++)
                {
                    if (!BitmapFont.IsPixelSet(text[c], column, row))
                    {
                        continue;
                    }

                    for (int dy = 0; dy < FontScale; dy++)
                    {
                        for (int dx = 0; dx < FontScale; dx++)
                        {
                            Blend(glyphLeft + (column * FontScale) + dx, originY + (row * FontScale) + dy, rgba, 1);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Encodes the image as PNG.
    /// </summary>
    /// <returns>The PNG file content.</returns>
    public byte[] ToPng()
    {
        using Image<Rgba32> image = Image.LoadPixelData<Rgba32>(_pixels, Width, Height);
        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Gets the color of a pixel (for tests).
    /// </summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    public Rgba32 GetPixel(int x, int y) => _pixels[(y * Width) + x];

    /// <summary>
    /// Parses a CSS color written as <c>#rrggbb</c>.
    /// </summary>
    /// <param name="color">The color.</param>
    internal static Rgba32 ParseColor(string color)
    {
        if (color is { Length: 7 } && color[0] == '#'
            && uint.TryParse(color.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
        {
            return new Rgba32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        return new Rgba32(0, 0, 0, 255);
    }

    /// <summary>
    /// Adds the anti-aliased coverage of a thick segment to the coverage mask.
    /// </summary>
    private void AccumulateSegment(double x1, double y1, double x2, double y2, double halfWidth)
    {
        if (!double.IsFinite(x1) || !double.IsFinite(y1) || !double.IsFinite(x2) || !double.IsFinite(y2))
        {
            return;
        }

        double reach = halfWidth + 1;
        int minX = Math.Max(0, (int)Math.Floor(Math.Min(x1, x2) - reach));
        int maxX = Math.Min(Width - 1, (int)Math.Ceiling(Math.Max(x1, x2) + reach));
        int minY = Math.Max(0, (int)Math.Floor(Math.Min(y1, y2) - reach));
        int maxY = Math.Min(Height - 1, (int)Math.Ceiling(Math.Max(y1, y2) + reach));
        if (minX > maxX || minY > maxY)
        {
            return;
        }

        double dx = x2 - x1;
        double dy = y2 - y1;
        double lengthSquared = (dx * dx) + (dy * dy);
        for (int py = minY; py <= maxY; py++)
        {
            for (int px = minX; px <= maxX; px++)
            {
                // Distance from the pixel center to the segment.
                double cx = px + 0.5;
                double cy = py + 0.5;
                double t = lengthSquared == 0 ? 0 : Math.Clamp((((cx - x1) * dx) + ((cy - y1) * dy)) / lengthSquared, 0, 1);
                double ex = cx - (x1 + (t * dx));
                double ey = cy - (y1 + (t * dy));
                double distance = Math.Sqrt((ex * ex) + (ey * ey));
                AddCoverage(px, py, halfWidth + 0.5 - distance);
            }
        }
    }

    /// <summary>
    /// Adds the anti-aliased coverage of a disc, or of a ring of half-thickness <paramref name="halfWidth"/>.
    /// </summary>
    private void AccumulateCircle(double centerX, double centerY, double radius, bool ring, double halfWidth)
    {
        double reach = radius + halfWidth + 1;
        int minX = Math.Max(0, (int)Math.Floor(centerX - reach));
        int maxX = Math.Min(Width - 1, (int)Math.Ceiling(centerX + reach));
        int minY = Math.Max(0, (int)Math.Floor(centerY - reach));
        int maxY = Math.Min(Height - 1, (int)Math.Ceiling(centerY + reach));
        for (int py = minY; py <= maxY; py++)
        {
            for (int px = minX; px <= maxX; px++)
            {
                double distance = Math.Sqrt(Math.Pow(px + 0.5 - centerX, 2) + Math.Pow(py + 0.5 - centerY, 2));
                double coverage = ring ? halfWidth + 0.5 - Math.Abs(distance - radius) : radius + 0.5 - distance;
                AddCoverage(px, py, coverage);
            }
        }
    }

    /// <summary>
    /// Records the coverage of a pixel (the maximum wins) and extends the dirty area.
    /// </summary>
    private void AddCoverage(int x, int y, double coverage)
    {
        if (coverage <= 0)
        {
            return;
        }

        int index = (y * Width) + x;
        _coverage[index] = Math.Max(_coverage[index], (float)Math.Min(1, coverage));
        _dirtyMinX = Math.Min(_dirtyMinX, x);
        _dirtyMinY = Math.Min(_dirtyMinY, y);
        _dirtyMaxX = Math.Max(_dirtyMaxX, x);
        _dirtyMaxY = Math.Max(_dirtyMaxY, y);
    }

    /// <summary>
    /// Blends the coverage mask with the given color, then clears the mask.
    /// </summary>
    private void CompositeCoverage(Rgba32 color)
    {
        for (int y = _dirtyMinY; y <= _dirtyMaxY; y++)
        {
            for (int x = _dirtyMinX; x <= _dirtyMaxX; x++)
            {
                int index = (y * Width) + x;
                float coverage = _coverage[index];
                if (coverage > 0)
                {
                    Blend(x, y, color, coverage);
                    _coverage[index] = 0;
                }
            }
        }

        ResetDirtyArea();
    }

    /// <summary>
    /// Marks the coverage mask as empty.
    /// </summary>
    private void ResetDirtyArea()
    {
        _dirtyMinX = int.MaxValue;
        _dirtyMinY = int.MaxValue;
        _dirtyMaxX = int.MinValue;
        _dirtyMaxY = int.MinValue;
    }

    /// <summary>
    /// Blends a color over a pixel ("source over" with an opaque destination).
    /// </summary>
    private void Blend(int x, int y, Rgba32 color, float alpha)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height || alpha <= 0)
        {
            return;
        }

        ref Rgba32 destination = ref _pixels[(y * Width) + x];
        alpha = Math.Min(1, alpha);
        destination.R = (byte)Math.Round((color.R * alpha) + (destination.R * (1 - alpha)));
        destination.G = (byte)Math.Round((color.G * alpha) + (destination.G * (1 - alpha)));
        destination.B = (byte)Math.Round((color.B * alpha) + (destination.B * (1 - alpha)));
        destination.A = 255;
    }
}

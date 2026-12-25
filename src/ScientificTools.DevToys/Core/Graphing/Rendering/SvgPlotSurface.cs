using System.Globalization;
using System.Security;
using System.Text;

namespace ScientificTools.Core.Graphing.Rendering;

/// <summary>
/// An <see cref="IPlotSurface"/> producing a standalone SVG document.
/// </summary>
internal sealed class SvgPlotSurface : IPlotSurface
{
    private const double FontSize = 12;
    private const double AverageCharacterWidth = FontSize * 0.6;
    private readonly StringBuilder _body = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="SvgPlotSurface"/> class.
    /// </summary>
    /// <param name="width">The width of the document, in pixels.</param>
    /// <param name="height">The height of the document, in pixels.</param>
    public SvgPlotSurface(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
    }

    /// <inheritdoc/>
    public int Width { get; }

    /// <inheritdoc/>
    public int Height { get; }

    /// <inheritdoc/>
    public double TextHeight => FontSize;

    /// <inheritdoc/>
    public double MeasureText(string text) => (text?.Length ?? 0) * AverageCharacterWidth;

    /// <inheritdoc/>
    public void FillRectangle(double x, double y, double width, double height, string color, double opacity = 1)
    {
        _body.Append(CultureInfo.InvariantCulture, $"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(width)}\" height=\"{F(height)}\" fill=\"{Escape(color)}\"");
        if (opacity < 1)
        {
            _body.Append(CultureInfo.InvariantCulture, $" fill-opacity=\"{F(opacity)}\"");
        }

        _body.Append("/>\n");
    }

    /// <inheritdoc/>
    public void StrokeRectangle(double x, double y, double width, double height, string color, double thickness)
        => _body.Append(CultureInfo.InvariantCulture, $"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(width)}\" height=\"{F(height)}\" fill=\"none\" stroke=\"{Escape(color)}\" stroke-width=\"{F(thickness)}\"/>\n");

    /// <inheritdoc/>
    public void DrawLine(double x1, double y1, double x2, double y2, string color, double thickness)
        => _body.Append(CultureInfo.InvariantCulture, $"<line x1=\"{F(x1)}\" y1=\"{F(y1)}\" x2=\"{F(x2)}\" y2=\"{F(y2)}\" stroke=\"{Escape(color)}\" stroke-width=\"{F(thickness)}\"/>\n");

    /// <inheritdoc/>
    public void DrawPolyline(IReadOnlyList<(double X, double Y)> points, string color, double thickness)
    {
        if (points.Count < 2)
        {
            return;
        }

        _body.Append("<polyline points=\"");
        for (int i = 0; i < points.Count; i++)
        {
            if (i > 0)
            {
                _body.Append(' ');
            }

            _body.Append(F(points[i].X)).Append(',').Append(F(points[i].Y));
        }

        _body.Append(CultureInfo.InvariantCulture, $"\" fill=\"none\" stroke=\"{Escape(color)}\" stroke-width=\"{F(thickness)}\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/>\n");
    }

    /// <inheritdoc/>
    public void DrawCircle(double centerX, double centerY, double radius, string? fill, string? stroke, double strokeThickness, string? tooltip = null)
    {
        _body.Append(CultureInfo.InvariantCulture, $"<circle cx=\"{F(centerX)}\" cy=\"{F(centerY)}\" r=\"{F(radius)}\" fill=\"{Escape(fill ?? "none")}\"");
        if (stroke is not null)
        {
            _body.Append(CultureInfo.InvariantCulture, $" stroke=\"{Escape(stroke)}\" stroke-width=\"{F(strokeThickness)}\"");
        }

        if (string.IsNullOrEmpty(tooltip))
        {
            _body.Append("/>\n");
        }
        else
        {
            _body.Append("><title>").Append(Escape(tooltip)).Append("</title></circle>\n");
        }
    }

    /// <inheritdoc/>
    public void DrawText(double x, double top, string text, string color, TextAlignment alignment = TextAlignment.Start)
    {
        string anchor = alignment switch
        {
            TextAlignment.Middle => "middle",
            TextAlignment.End => "end",
            _ => "start",
        };

        // The baseline sits at about 80% of the font size below the top of the line.
        double baseline = top + (FontSize * 0.8);
        _body.Append(CultureInfo.InvariantCulture, $"<text x=\"{F(x)}\" y=\"{F(baseline)}\" fill=\"{Escape(color)}\" text-anchor=\"{anchor}\">{Escape(text)}</text>\n");
    }

    /// <summary>
    /// Returns the complete SVG document.
    /// </summary>
    public string ToSvg()
    {
        var document = new StringBuilder();
        document.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        document.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{Width}\" height=\"{Height}\" viewBox=\"0 0 {Width} {Height}\" font-family=\"Segoe UI, Helvetica, Arial, sans-serif\" font-size=\"{F(FontSize)}\">\n");
        document.Append(_body);
        document.Append("</svg>\n");
        return document.ToString();
    }

    /// <summary>
    /// Formats a coordinate with two decimals, in the invariant culture.
    /// </summary>
    private static string F(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>
    /// Escapes a text for XML content and attributes.
    /// </summary>
    private static string Escape(string text) => SecurityElement.Escape(text) ?? string.Empty;
}

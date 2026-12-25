using ScientificTools.Core.Graphing.Rendering;
using ScientificTools.Core.Graphing.Rendering.Raster;
using ScientificTools.Models;
using ScientificTools.Models.Graphing;

namespace ScientificTools.Core.Graphing.Export;

/// <summary>
/// Renders a graph as an image file content (PNG or SVG).
/// </summary>
internal static class GraphExportService
{
    /// <summary>
    /// Renders the scene in the requested format.
    /// </summary>
    /// <param name="scene">The scene to render.</param>
    /// <param name="format">The image format.</param>
    /// <param name="width">The image width, in pixels.</param>
    /// <param name="height">The image height, in pixels.</param>
    /// <returns>The file content.</returns>
    public static byte[] Render(PlotScene scene, ExportFormat format, int width, int height)
        => format switch
        {
            ExportFormat.Svg => System.Text.Encoding.UTF8.GetBytes(RenderSvg(scene, width, height)),
            ExportFormat.Png => RenderPng(scene, width, height),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
        };

    /// <summary>
    /// Renders the scene as an SVG document.
    /// </summary>
    /// <param name="scene">The scene to render.</param>
    /// <param name="width">The document width, in pixels.</param>
    /// <param name="height">The document height, in pixels.</param>
    public static string RenderSvg(PlotScene scene, int width, int height)
    {
        var surface = new SvgPlotSurface(width, height);
        PlotComposer.Compose(surface, scene);
        return surface.ToSvg();
    }

    /// <summary>
    /// Renders the scene as a PNG image.
    /// </summary>
    /// <param name="scene">The scene to render.</param>
    /// <param name="width">The image width, in pixels.</param>
    /// <param name="height">The image height, in pixels.</param>
    public static byte[] RenderPng(PlotScene scene, int width, int height)
    {
        var surface = new RasterPlotSurface(width, height);
        PlotComposer.Compose(surface, scene);
        return surface.ToPng();
    }

    /// <summary>
    /// Gets the file extension of a format, including the dot.
    /// </summary>
    /// <param name="format">The image format.</param>
    public static string GetFileExtension(ExportFormat format) => format == ExportFormat.Svg ? ".svg" : ".png";
}

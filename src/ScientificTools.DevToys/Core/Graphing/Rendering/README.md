# Rendering

Drawing of the graphs.

## Folders

| Folder | Role |
| --- | --- |
| [Raster](Raster/README.md) | Bitmap drawing. |

## Files

| File | Role |
| --- | --- |
| `AxisTicks.cs` | Computes "nice" graduations (1, 2 or 5 times a power of ten) for an axis. |
| `IPlotSurface.cs` | A drawing target (SVG document, raster image...) used by `PlotComposer`. |
| `PlotColors.cs` | Distinct colors assigned to the curves, readable on both light and dark backgrounds. |
| `PlotComposer.cs` | Draws a `PlotScene` (grid, axes, graduations, curves, remarkable points and legend) on any `IPlotSurface`, so that SVG and PNG exports share the exact same layout. |
| `PlotScene.cs` | Everything needed to draw a graph. |
| `SvgPlotSurface.cs` | An `IPlotSurface` producing a standalone SVG document. |

# Raster

Bitmap drawing.

## Files

| File | Role |
| --- | --- |
| `BitmapFont.cs` | A tiny 5×7 pixel font covering printable ASCII, used to write labels in PNG exports without depending on system fonts (which differ between Windows, macOS and Linux). |
| `RasterPlotSurface.cs` | An `IPlotSurface` rasterizing shapes into an RGBA pixel buffer, with anti-aliasing. |

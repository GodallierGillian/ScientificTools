# Analysis

Sampling, curve tracing and remarkable points.

## Files

| File | Role |
| --- | --- |
| `FunctionAnalyzer.cs` | Detects remarkable points of curves over the visible range: roots, y-intercept, local extrema and intersections. |
| `ImplicitCurveTracer.cs` | Traces the curve of an equation, written F(x, y) = 0, with the marching squares algorithm. |
| `PlotSampler.cs` | Samples a curve into polylines, split at undefined values and discontinuities (e.g. the asymptotes of tan(x)). |

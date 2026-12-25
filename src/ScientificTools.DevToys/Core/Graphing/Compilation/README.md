# Compilation

Compilation of functions for plotting.

## Files

| File | Role |
| --- | --- |
| `CompiledPlotFunction.cs` | A curve ready to be analyzed and drawn. |
| `FunctionInliner.cs` | Replaces the calls to other curves by their expression: with `f(x) = x^2`, `f(x + 1) - 2` becomes `(x + 1)^2 - 2`. |
| `JavaScriptEmitter.cs` | Translates an expression tree into a JavaScript expression of `x` (and `y` for equations), evaluated by the interactive plotter. |
| `PlotFunctionCompiler.cs` | Turns the text typed in the plotter into a `CompiledPlotFunction`: a function of x (`f(x) = x * log2(x)`, `y = x^2`, `sin(x)`) or an equation (`x^2 + y^2 = 1`, `x = 3`). |

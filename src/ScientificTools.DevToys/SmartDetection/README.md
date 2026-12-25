# SmartDetection

Detectors that let DevToys suggest a tool from the clipboard content.

## Files

| File | Role |
| --- | --- |
| `MathExpressionDataTypeDetector.cs` | Smart detection: offers the calculator when the clipboard holds a math expression such as `2 * sin(pi / 4)`. |
| `MathExpressionDetection.cs` | Decides whether a text, typically taken from the clipboard, is a math expression worth opening in the calculator. |
| `QuantityDataTypeDetector.cs` | DevToys smart detection: when the clipboard contains a quantity such as "1.5 GiB", "100 km/h" or "-40 °F", DevToys suggests the "Unit converter" tool, which opens with the right category and unit. |

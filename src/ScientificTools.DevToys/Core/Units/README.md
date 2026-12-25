# Units

Unit conversion.

## Files

| File | Role |
| --- | --- |
| `QuantityParser.cs` | Parses the numbers typed by the user. |
| `UnitConversionService.cs` | Business logic of the converter: resolves unit symbols, parses quantities and converts values. |
| `ValueFormatter.cs` | Turns converted values into text, for the screen (localized, digits grouped) or for the clipboard (invariant, no grouping: ready to be pasted into code). |

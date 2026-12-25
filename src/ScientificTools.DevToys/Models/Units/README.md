# Units

Units, quantities and conversion results.

## Files

| File | Role |
| --- | --- |
| `ConversionResult.cs` | A value converted into one unit. |
| `CopyMode.cs` | What the "Copy" buttons put in the clipboard. |
| `NumericValue.cs` | A number that is held exactly as a `decimal` (28-29 significant digits) whenever possible, and falls back to a `double` when it is out of the decimal range (about ±7.9 × 10²⁸, or a non-zero magnitude below 10⁻²⁸). |
| `ParsedQuantity.cs` | Result of parsing a user input such as `1.5e6`, `1 048 576` or `1.5 GiB`. |
| `Precision.cs` | Number of decimal places used to display a converted value, or "exact" (not rounded). |
| `UnitCategory.cs` | Families of units that can be converted into each other. |
| `UnitColumn.cs` | Column in which a unit is displayed in the result grid. |
| `UnitDefinition.cs` | Definition of a unit and of its relation to the base unit of its category. |

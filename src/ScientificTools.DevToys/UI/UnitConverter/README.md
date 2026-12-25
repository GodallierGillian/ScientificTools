# UnitConverter

Interface and command line of the Unit Converter tool.

## Files

| File | Role |
| --- | --- |
| `UnitConverterCliCommand.cs` | Command line version of the tool. devtoys.cli units --input "1.5 GiB" # every data storage unit, two sections (SI / IEC) devtoys.cli units -i 1.5e6 --from B --to MiB -p 4 # a single value: 1.4305 devtoys.cli units -i "100 km/h" -t mph --symbol # 62.137119223733396961743418436 mph Numbers are printed with the invariant culture (dot as decimal separator, no grouping) so that the output can be reused by scripts. |
| `UnitConverterGuiTool.cs` | Graphical tool "Unit converter". |
| `UnitTexts.cs` | Localized texts of the catalog: category names, column titles, unit names and symbols. |

# ScientificCalculator

Interface and command line of the Scientific Calculator tool.

## Files

| File | Role |
| --- | --- |
| `MathematicsToolGroup.cs` | "Mathematics" group of the DevToys side bar, hosting the calculator. |
| `ScientificCalculatorCommandLineTool.cs` | Command line version of the calculator: `devtoys.cli calc -e "2 * sin(pi / 4)"` or `devtoys.cli calc -e "x^2 + y^2 = 1" --analyze`. |
| `ScientificCalculatorGuiTool.Calculator.cs` | Evaluator pane: expression input with live result, keypad, history and variables. |
| `ScientificCalculatorGuiTool.cs` | Scientific and programmer calculator: expression, keypad, history and variables. |

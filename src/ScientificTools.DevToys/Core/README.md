# Core

Business logic, independent from the user interface.

## Folders

| Folder | Role |
| --- | --- |
| [Evaluation](Evaluation/README.md) | Evaluation of expressions and number formatting. |
| [Graphing](Graphing/README.md) | Function graphs. |
| [Parsing](Parsing/README.md) | Parsing of mathematical expressions. |
| [Units](Units/README.md) | Unit conversion. |

## Files

| File | Role |
| --- | --- |
| `CalculatorService.cs` | Stateful calculator session: evaluates statements, keeps user variables, the previous result (`ans`) and the history of committed calculations. |
| `CalculatorSession.cs` | Calculator session shared by the scientific calculator and the graphing calculator: variables, `ans` and angle unit typed in one tool are used by the other. |

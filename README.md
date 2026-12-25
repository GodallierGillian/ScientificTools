# ScientificTools

A [DevToys](https://devtoys.app) 2 extension, 100 % offline, available in English and French. It adds a **Mathematics** group with three tools:

- **Scientific Calculator**: expressions, variables, history, and a choice of three keypads.
- **Graphing Calculator**: up to 6 functions of x or equations such as `x^2 + y^2 = 1`, which can call each other, with a keypad, remarkable points, PNG and SVG export.
- **Unit converter**: data, transfer rates and physical units, all at once and exact.

It replaces the former `Scientific-Calculator` and `Unit-Converter` extensions: uninstall them first, since they declare the same tools and commands.

The user guide, with screenshots, is in the [wiki](https://github.com/GodallierGillian/ScientificTools/wiki).

## Command line

```sh
devtoys.cli calc -e "2 * sin(pi / 4)"
devtoys.cli units -i "1.5 GiB" --to MB
```

## Project layout

| Folder | Content |
|---|---|
| `src/ScientificTools.DevToys/Core` | Parser, evaluation, graphs (`Graphing`) and conversions (`Units`), without user interface. |
| `src/ScientificTools.DevToys/UI` | The three tools and the two commands. |
| `src/ScientificTools.DevToys/SmartDetection` | Clipboard detection of expressions and quantities. |
| `src/ScientificTools.DevToys/Assets/Web` | Web assets shown in the web views. |
| `src/ScientificTools.DevToys/Resources` | Texts in English and French. |
| `tests/ScientificTools.DevToys.Tests` | xUnit tests. |
| `tools/ScientificTools.DocsGenerator` | Screenshots of the wiki, taken by `generate-docs.ps1`. |

## Development

Every folder has a `README.md` describing its role and files: start with [src/ScientificTools.DevToys](src/ScientificTools.DevToys/README.md).

Prerequisites: .NET 8 SDK or later, and DevToys 2.

```sh
dotnet test ScientificTools.DevToys.sln
dotnet pack src/ScientificTools.DevToys -c Release -o artifacts
```

To debug inside DevToys, set the `DevToysGuiDebugEntryPoint` variable to the path of `DevToys.exe`, then press F5 in VS Code or start the "DevToys GUI" profile in Visual Studio.

## License

Apache 2.0: see [LICENSE](LICENSE) and [NOTICE](NOTICE).

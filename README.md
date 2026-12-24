# DevToys extension template

Minimal starting point for a DevToys 2.x extension: a single tool that shows "Hello".

## Files

| File | Role |
|---|---|
| `DemoToolGui.cs` | The tool: metadata (icon, group, titles) and UI (`View`). |
| `DemoToolAssemblyIdentifier.cs` | Lets DevToys find the resources (texts, fonts) of this assembly. |
| `DemoTool.resx` / `DemoTool.Designer.cs` | Localized texts (titles, description, labels). |
| `.vscode/`, `Properties/launchSettings.json` | Run DevToys in debug mode with the extension loaded. |

## Prerequisites

- .NET 10 SDK
- DevToys 2.x installed, and the environment variable `DevToysGuiDebugEntryPoint` set to the path of `DevToys.exe`
  (optionally `DevToysCliDebugEntryPoint` for the CLI).

## Run

- VS Code: F5 ("Lancer DevToys Debug").
- Visual Studio: pick the "DevToys GUI" profile and start.

DevToys loads the extension from the folder given by `EXTRAPLUGIN` (`bin/Debug/net10.0`).

## Create a new extension from this template

1. Copy the folder and rename `DemoTool` everywhere (file names, namespace, `[Name]`, `ResourceManagerBaseName`, class names).
2. Edit the texts in the `.resx`. When you add or rename an entry, also update `DemoTool.Designer.cs`
   (Visual Studio regenerates it automatically; `dotnet build` does not).
3. Build the UI in `View` (`using static DevToys.Api.GUI;`).

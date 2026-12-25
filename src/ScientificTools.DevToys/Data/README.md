# Data

Access to files, settings, the network and other external resources.

## Folders

| Folder | Role |
| --- | --- |
| [Interfaces](Interfaces/README.md) | Contracts of the data layer, which let the tests replace the real access. |

## Files

| File | Role |
| --- | --- |
| `InMemoryUnitRepository.cs` | `IUnitRepository` implementation backed by a built-in, read-only catalog. |
| `LocalFileStorageService.cs` | Saves files on the local file system through the save dialog provided by DevToys. |

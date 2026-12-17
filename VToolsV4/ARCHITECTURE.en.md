# VTools Core architecture

[Tiếng Việt](ARCHITECTURE.md)

The add-in uses a single C#/WPF project for Revit 2022–2027. Each build configuration selects the Revit API libraries and .NET target for the corresponding release year.

| Revit | Framework |
| --- | --- |
| 2022–2024 | .NET Framework 4.8 |
| 2025–2026 | .NET 8 |
| 2027 | .NET 10 |

## How Revit loads and runs the add-in

- The [manifest](VToolsCore.addin) registers `VToolsV4.Application` in the `VToolsCore.dll` assembly.
- [Application.cs](Application.cs) loads WPF resources, creates the ribbon tab, and registers commands for each module.
- [Commands](Commands) contains commands that implement `IExternalCommand`. Commands that open windows typically use [BaseCommand](Core/BaseCommand.cs) to obtain an `IRevitContext` and pass it to the module.
- Shared WPF styles are in [Resources/Styles.xaml](Resources/Styles.xaml). English and Vietnamese strings are stored in two `Strings*.resx` files.

See the [repository README](../README.en.md) for installation instructions and the tool list. When editing the manifest, refer to the [Autodesk add-in registration guide](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API/files/Revit_API_Developers_Guide/Introduction/Add_In_Integration/Revit_API_Revit_API_Developers_Guide_Introduction_Add_In_Integration_Add_in_Registration_html.html).

## Layer dependencies

```text
Revit ribbon → Command → Composition → View + ViewModel
                                            ↓
                                 Use case / port + DTO
                                            ↑
                                     Revit gateway
                                            ↓
                              IRevitContext.Executor
```

The ViewModel holds UI state and invokes operations through the interfaces in `Ports`. The gateway works directly with `Document`, `Element`, `Solid`, and `Transaction`. When an operation starts from a modeless window, the gateway calls the Revit API in an executor callback and returns the results to the UI as DTOs. Use cases and rules written in plain C# can be reused across workflows without creating Revit objects.

[Core](Core/README.en.md) contains the executor, adapters, localization, progress tracking, logging, and utilities. See the [module organization guide](FEATURE_MIGRATION_PROMPT.en.md) when adding a feature.

## Formwork Manager structure

`Models` contains data types, `Ports` defines interfaces, and `Infrastructure` implements Revit API operations. `Views` and `ViewModels` handle the UI. When extracting more business logic, keep Revit geometry processing and parameter writes in the gateway. Put plain C# calculations in a business logic class or service, and wire the components together in `Composition`. The UI manages the progress window. The class that runs the task updates progress and handles cancellation requests.

See [Formwork Manager](FormworkManager/README.en.md) and the [SolidManager guide](Core/_Class/README.md).

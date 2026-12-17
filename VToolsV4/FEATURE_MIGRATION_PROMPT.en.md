# Organizing modules and migrating features to VTools Core

[Tiếng Việt](FEATURE_MIGRATION_PROMPT.md)

When migrating a feature to VTools Core, identify how the command is invoked, the UI workflow, inputs and outputs, Revit transactions, how settings are stored, and any bundled assets. Compare the feature with an existing module and the [add-in architecture](ARCHITECTURE.en.md).

## Module structure

| Folder | Responsibility |
| --- | --- |
| `Models` | DTOs, business state, and plain C# data types |
| `Ports` | Interfaces used by the ViewModel or use case |
| `Infrastructure` | Revit API access, geometry processing, transaction management, and conversion to and from DTOs |
| `Services` / `UseCases` | Business rules, file operations, or workflows with clearly defined inputs and outputs |
| `Views` / `ViewModels` | WPF UI, commands, state for data binding, and reporting |
| `Composition` | ViewModel construction and wiring interfaces to concrete implementations |

Keep Revit objects in the gateway or other infrastructure classes. For operations from modeless windows, call the Revit API through `IRevitContext.Executor`. Convert units when moving data into or out of a component that uses a different unit system. For models with existing data, preserve shared parameter names, types, and GUIDs.

Put the command class in `Commands` and register the ribbon button in `Application.cs`. Add icons, translations, and documentation for the module as needed. [Copy Parameter](CopyParameter/README.en.md) shows a module with a gateway. [Tool1](Tool1/README.en.md) is a sample WPF command that uses MVVM.

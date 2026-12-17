# Shared infrastructure

[Tiếng Việt](README.md)

| Component | Responsibility |
| --- | --- |
| [BaseCommand](BaseCommand.cs) | Receives `UIApplication`, creates a `RevitContext`, and opens the command window. |
| [IRevitContext](IRevitContext.cs) | Provides the executor, the adapter, and common operations for the Revit session. |
| [IRevitExecutor](IRevitExecutor.cs) and [RevitExternalEventRunner](RevitExternalEventRunner.cs) | Run callbacks in a Revit `ExternalEvent` and return results to the awaiting task. |
| [Adapters](Adapters/README.en.md) | Provide a common interface for handling API differences across Revit versions. |
| [ViewModels](ViewModels) and [ProgressView](Views/PROGRESS_USAGE.en.md) | Support data binding, WPF commands, and progress display. |
| [LocalizationManager](LocalizationManager.cs) and [LocalizeExtension](LocalizeExtension.cs) | Read English and Vietnamese resources and update displayed strings through bindings. |
| [Logging](Logging) | Captures logs by Revit version and provides data for reports. |
| [SolidManager](_Class/README.md) | Extracts and processes Revit solids (`Solid`). |

Use `context.Executor.RunAsync(...)` to call the Revit API from a modeless window. Work with `Document` or `Element` within the callback and return the data the UI needs. The older `RevitHandler` uses the `Idling` event.

## WPF localization

In XAML, declare `xmlns:core="clr-namespace:VToolsV4.Core"` and use `{core:Localize Key}` to update labels when the active language changes. For labels next to counts or measurements, two `Run` elements let the label and value update through separate bindings. [Example in Create Tiles](../CreateTiles/Views/CreateTilesView.xaml)

In code-behind, use `LocalizationManager.Instance.GetString(key, args)` to resolve the string in the active language when creating a message. Reuse keys with the same meaning where possible. Add each new key to both resource files and use the same argument indices in both translations. [Default English resources](../Resources/Strings.resx) · [Vietnamese resources](../Resources/Strings.vi.resx)

The 16-view audit passed builds in `Debug2022` and `Debug2025`. All 286 checked keys matched between the compiled `Debug2025` resources and both `.resx` files. In-Revit language switching and layout remain unverified. [Review procedure (Vietnamese)](../../docs/ai/skills/localize-wpf-views/SKILL.md) · [Translation coverage](../../docs/LanguageSwitcher/README.en.md#translation-coverage)

# Displaying progress

[Tiếng Việt](PROGRESS_USAGE.md)

[ProgressView](ProgressView.xaml.cs) displays the state of [ProgressViewModel](../ViewModels/ProgressViewModel.cs). Use `IsIndeterminate` when the total amount of work is unknown. When you can determine how much work is complete, call `UpdateProgress`. Set `CanCancel` to allow the user to request cancellation. The task checks `IsCancelled` at points where it can stop, such as between batches of elements.

```csharp
var progress = new ProgressViewModel
{
    Title = LocalizationManager.Instance.GetString("Progress_Title"),
    IsIndeterminate = false,
    CanCancel = true
};

var window = new ProgressView(progress);
window.Show();

try
{
    await RunWorkAsync(progress);
}
finally
{
    window.Close();
}
```

Create and close the window on the UI thread. Perform Revit API operations in the `IRevitContext.Executor` callback. If the task reports progress from a background thread, use the dispatcher to update bindings on the UI thread. In Revit 2022, `ProgressView.Show()` uses an internal WinForms window so progress remains visible while the task runs.

The default title and cancel button have English and Vietnamese translations, including in the Revit 2022 WinForms window. When supplying a custom title or message, look it up in the active language before assigning it. [Localization guide](../README.en.md#wpf-localization)

[Tool1](../../Tool1/ViewModels/Tool1ViewModel.cs) shows how to report progress after each step and handle cancellation requests between steps.

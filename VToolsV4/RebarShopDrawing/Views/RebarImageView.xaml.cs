using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using VToolsV4.RebarShopDrawing.Models;
using VToolsV4.RebarShopDrawing.ViewModels;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Views;
public partial class RebarImageView : Window
{
    private readonly RebarImageViewModel _vm;
    private readonly int _fixedColumnCount;
    public RebarImageView(RebarImageViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm;
        _fixedColumnCount = RebarGrid.Columns.Count;
        UpdateParameterColumns();
        vm.PropertyChanged += ViewModelChanged;
        Closed += (_, _) => vm.PropertyChanged -= ViewModelChanged;
        Loaded += async (_, _) => await Execute(vm.InitializeAsync);
        Closing += (_, e) => { if (vm.IsRunning) { e.Cancel = true; return; } if (!vm.Ready) return; try { vm.Save(); } catch (Exception ex) { Error(ex); e.Cancel = true; } };
    }
    private async Task Execute(Func<Task> operation)
    {
        try { await operation(); }
        catch (Exception ex) { Error(ex); }
    }
    private void Error(Exception ex)
    {
        _vm.Report.Error("Rebar Image: operation failed.", ex);
        MessageBox.Show(this, ex.Message, Translate("Ribbon_RebarImage"));
    }
    private void OpenHelp(object sender, RoutedEventArgs e)
    {
        try
        {
            string directory = Path.GetDirectoryName(typeof(RebarImageView).Assembly.Location)!;
            string guide = Path.Combine(directory, "Help", "RebarImage", "index.html");
            if (!File.Exists(guide))
                throw new FileNotFoundException(Translate("Rebar_ImageHelpMissing", guide), guide);

            Process.Start(new ProcessStartInfo(guide) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }
    private async Task Select(RebarSelectionMode mode)
    {
        var previousState = WindowState;
        WindowState = WindowState.Minimized;
        try { await Execute(() => _vm.SelectAsync(mode, CategoryList.SelectedItems.Cast<HostCategory>().Select(c => c.Id).ToArray())); }
        finally { WindowState = previousState; Activate(); }
    }
    private async void SelectRebar(object sender, RoutedEventArgs e) => await Select(RebarSelectionMode.Rebar);
    private async void SelectHost(object sender, RoutedEventArgs e) => await Select(RebarSelectionMode.Host);
    private async void SelectCategory(object sender, RoutedEventArgs e)
    {
        CategoryToggle.IsChecked = false;
        await Select(RebarSelectionMode.Category);
    }
    private void CategoryPopupOpened(object sender, EventArgs e) => CategoryList.Focus();
    private void CategoryPopupKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        CategoryToggle.IsChecked = false;
        CategoryToggle.Focus();
        e.Handled = true;
    }
    private async void ChooseColumns(object sender, RoutedEventArgs e)
    {
        await Execute(async () =>
        {
            var picker = new RebarParameterColumnsView(_vm.ParameterNames, _vm.ParameterColumns) { Owner = this };
            if (picker.ShowDialog() == true)
                await _vm.ApplyParameterColumnsAsync(picker.SelectedColumns);
        });
        ColumnsButton.Focus();
    }
    private void ViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RebarImageViewModel.ParameterColumns))
            UpdateParameterColumns();
    }
    private void UpdateParameterColumns()
    {
        while (RebarGrid.Columns.Count > _fixedColumnCount)
            RebarGrid.Columns.RemoveAt(RebarGrid.Columns.Count - 1);

        var cellStyle = (Style)FindResource("RebarCellText");
        var headerTemplate = (DataTemplate)FindResource("RebarParameterHeader");
        for (int i = 0; i < _vm.ParameterColumns.Count; i++)
        {
            RebarGrid.Columns.Add(new DataGridTextColumn
            {
                Header = _vm.ParameterColumns[i],
                // A plain TextBlock keeps underscores in Revit names visible.
                HeaderTemplate = headerTemplate,
                Binding = new Binding($"ParameterValues[{i}]")
                {
                    Mode = BindingMode.OneWay,
                    TargetNullValue = "—",
                    FallbackValue = "—"
                },
                Width = DataGridLength.SizeToHeader,
                MinWidth = 116,
                CanUserSort = false,
                ElementStyle = cellStyle
            });
        }
    }
    private void TogglePreview(object sender, RoutedEventArgs e)
    {
        bool show = PreviewPane.Visibility == Visibility.Collapsed;
        PreviewPane.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        PreviewDivider.Width = new GridLength(show ? 12 : 0);
        PreviewColumn.MinWidth = show ? 320 : 0;
        PreviewColumn.Width = show ? new GridLength(36, GridUnitType.Star) : new GridLength(0);
    }
    private async void CreateImages(object sender, RoutedEventArgs e) => await Execute(() => _vm.RunAsync(ImageOperation.Create));
    private async void Apply(object sender, RoutedEventArgs e) => await Execute(() => _vm.RunAsync(ImageOperation.Apply));
    private async void Reload(object sender, RoutedEventArgs e)
    {
        if (ChooseFolder()) await Execute(() => _vm.RunAsync(ImageOperation.Reload));
    }
    private void Browse(object sender, RoutedEventArgs e) => ChooseFolder();
    private bool ChooseFolder()
    {
#if REVIT_NETFRAMEWORK
        using var dialog = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = _vm.Folder };
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return false;
        _vm.Folder = dialog.SelectedPath;
#else
        var dialog = new Microsoft.Win32.OpenFolderDialog { InitialDirectory = _vm.Folder };
        if (dialog.ShowDialog(this) != true) return false;
        _vm.Folder = dialog.FolderName;
#endif
        return true;
    }
    private void PreviewClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) OpenPreviewFile(sender, e);
    }
    private void OpenPreviewFile(object sender, RoutedEventArgs e)
    {
        try { _vm.OpenFile(); } catch (Exception ex) { Error(ex); }
    }
    private void PreviewUpdated(object sender, DataTransferEventArgs e) => SetZoom(1);
    private void PreviewPaneResized(object sender, SizeChangedEventArgs e)
    {
        // Keep the image visible while the settings panel uses part of the window height.
        LegendScroll.MaxHeight = Math.Max(60, e.NewSize.Height * 0.42);
    }
    private void FitPreview(object sender, RoutedEventArgs e) => SetZoom(1);
    private void ZoomIn(object sender, RoutedEventArgs e) => SetZoom(Math.Min(4, PreviewScale.ScaleX * 1.25));
    private void ZoomOut(object sender, RoutedEventArgs e) => SetZoom(Math.Max(1, PreviewScale.ScaleX / 1.25));

    private void SetZoom(double zoom)
    {
        PreviewScale.ScaleX = zoom;
        PreviewScale.ScaleY = zoom;
        ZoomOutButton.IsEnabled = zoom > 1;
        ZoomInButton.IsEnabled = zoom < 4;
        if (zoom == 1)
        {
            PreviewScroll.ScrollToTop();
            PreviewScroll.ScrollToLeftEnd();
        }
    }
}


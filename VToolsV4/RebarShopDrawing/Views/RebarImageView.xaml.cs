using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.RebarShopDrawing.Models;
using VToolsV4.RebarShopDrawing.ViewModels;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Views;
public partial class RebarImageView : Window
{
    private readonly RebarImageViewModel _vm;
    public RebarImageView(RebarImageViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm;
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
    private async Task Select(RebarSelectionMode mode)
    {
        WindowState = WindowState.Minimized;
        try { await Execute(() => _vm.SelectAsync(mode, CategoryList.SelectedItems.Cast<HostCategory>().Select(c => c.Id).ToArray())); }
        finally { WindowState = WindowState.Normal; Activate(); }
    }
    private async void SelectRebar(object sender, RoutedEventArgs e) => await Select(RebarSelectionMode.Rebar);
    private async void SelectHost(object sender, RoutedEventArgs e) => await Select(RebarSelectionMode.Host);
    private async void SelectCategory(object sender, RoutedEventArgs e) => await Select(RebarSelectionMode.Category);
    private async void AddParameter(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ParameterPicker.SelectedItem is string name)
        {
            ParameterPicker.SelectedItem = null;
            await Execute(() => _vm.AddParameterAsync(name));
        }
    }
    private async void RefreshParameters(object sender, RoutedEventArgs e) => await Execute(_vm.RefreshAsync);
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
        if (e.ClickCount == 2) try { _vm.OpenFile(); } catch (Exception ex) { Error(ex); }
    }
}


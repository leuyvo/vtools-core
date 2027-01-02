using System;
using System.Windows;
using VToolsV4.Core.Views;
using VToolsV4.RebarShopDrawing.ViewModels;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Views;
public partial class RebarShapeView : Window
{
    private readonly RebarShapeViewModel _vm;
    public RebarShapeView(RebarShapeViewModel vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm;
        Loaded += async (_, _) => { try { await vm.InitializeAsync(); } catch (Exception ex) { ShowError(ex); } };
        Closing += (_, e) => { if (vm.IsRunning) { e.Cancel = true; return; } if (!vm.Ready) return; try { vm.Save(); } catch (Exception ex) { ShowError(ex); e.Cancel = true; } };
    }
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    private async void ReloadOptions(object sender, RoutedEventArgs e)
    {
        try { await _vm.InitializeAsync(); }
        catch (Exception ex) { ShowError(ex); }
    }
    private async void Place(object sender, RoutedEventArgs e)
    {
        try { await RevitSelectionWindow.RunAsync(this, _vm.PlaceAsync); }
        catch (Exception ex) { ShowError(ex); }
    }
    private void ShowError(Exception ex)
    {
        _vm.Report.Error("Rebar Shape: operation failed.", ex);
        MessageBox.Show(this, ex.Message, Translate("Ribbon_RebarShapeOptions"));
    }
}


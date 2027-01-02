using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VToolsV4.Core.ViewModels;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Core.Views;

public static class BatchToolHelp
{
    public static ICommand ShowCommand { get; } = new RelayCommand(Show);

    private static void Show(object? parameter)
    {
        if (parameter is not Button { Tag: string tool } button || Window.GetWindow(button) is not { } window)
            return;

        string addInDirectory = Path.GetDirectoryName(typeof(BatchToolHelp).Assembly.Location)!;
        string guide = Path.Combine(addInDirectory, "Help", tool, "index.html");
        if (!File.Exists(guide))
        {
            MessageBox.Show(window, Translate("BatchTool_HelpMissing", guide), window.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(guide) { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception ex)
        {
            MessageBox.Show(window, Translate("BatchTool_HelpOpenFailed", guide, ex.Message), window.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

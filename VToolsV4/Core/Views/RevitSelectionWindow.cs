using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace VToolsV4.Core.Views;

internal static class RevitSelectionWindow
{
    public static async Task RunAsync(object? parameter, Func<Task> select)
    {
        if (parameter is not Window window)
        {
            await select();
            return;
        }

        IInputElement? focusedElement = FocusManager.GetFocusedElement(window);
        window.Hide();
        try
        {
            await select();
        }
        finally
        {
            window.Show();
            window.Activate();
            await window.Dispatcher.InvokeAsync(() =>
            {
                if (window.IsActive && focusedElement is UIElement { IsEnabled: true, IsVisible: true })
                {
                    Keyboard.Focus(focusedElement);
                }
            }, DispatcherPriority.Input);
        }
    }
}

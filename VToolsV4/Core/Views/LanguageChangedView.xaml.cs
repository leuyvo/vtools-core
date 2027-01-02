using System.Windows;

namespace VToolsV4.Core.Views;

public partial class LanguageChangedView : Window
{
    public LanguageChangedView()
    {
        InitializeComponent();
        Loaded += (_, _) => Dismiss.Focus();
    }

    private void CloseWindow(object sender, RoutedEventArgs e) => Close();
}

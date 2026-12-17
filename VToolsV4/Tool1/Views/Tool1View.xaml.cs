// Project: vtools-core
// Component: Tool1 sample
// Purpose: Creates and binds the view model for the sample Tool1 window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

#if DEBUG
using System.Windows;
using VToolsV4.Core;
using VToolsV4.Tool1.ViewModels;

namespace VToolsV4.Tool1.Views
{
    /// <summary>
    /// Interaction logic for Tool1View.xaml
    /// </summary>
    public partial class Tool1View : Window
    {
        public Tool1View(IRevitContext revitContext)
        {
            InitializeComponent();
            DataContext = new Tool1ViewModel(revitContext);

            System.Windows.MessageBox.Show(LocalizationManager.Instance.GetString(
                "Tool1_ThreadId", System.Threading.Thread.CurrentThread.ManagedThreadId));
        }
    }
}
#endif

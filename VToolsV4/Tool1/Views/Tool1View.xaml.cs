// Project: vtools-core
// Component: Tool1 sample
// Purpose: Creates and binds the view model for the sample Tool1 window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

#if DEBUG
using System.Windows;
using System.Windows.Controls;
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
            var viewModel = new Tool1ViewModel(revitContext);
            DataContext = viewModel;
            Closed += (_, _) => viewModel.CancelRun();
        }

        private void SamplePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox { SelectedIndex: 1 } picker && DataContext is Tool1ViewModel viewModel)
            {
                if (viewModel.LoadSampleCommand.CanExecute(null))
                    viewModel.LoadSampleCommand.Execute(null);
                picker.SelectedIndex = 0;
            }
        }
    }
}
#endif

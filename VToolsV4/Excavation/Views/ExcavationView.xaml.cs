// Project: vtools-core
// Component: Excavation
// Purpose: Binds the Excavation window to its view model.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Excavation.ViewModels;

namespace VToolsV4.Excavation.Views
{
    public partial class ExcavationView : Window
    {
        public ExcavationView(ExcavationViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Closed += (_, _) => viewModel.SaveSettings();
        }
    }
}

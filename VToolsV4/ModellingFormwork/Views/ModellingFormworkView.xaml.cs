// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Binds the Modelling Formwork window to its view model.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.ModellingFormwork.ViewModels;

namespace VToolsV4.ModellingFormwork.Views
{
    public partial class ModellingFormworkView : Window
    {
        public ModellingFormworkView(ModellingFormworkViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}

// Project: vtools-core
// Component: Grid Get
// Purpose: Loads the grid summary when the window opens and saves settings when it closes.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.GridGet.ViewModels;

namespace VToolsV4.GridGet.Views
{
    public partial class GridGetView : Window
    {
        private readonly GridGetViewModel _viewModel;

        public GridGetView(GridGetViewModel viewModel)
        {
            _viewModel = viewModel;
            InitializeComponent();
            DataContext = viewModel;
            Loaded += OnLoaded;
            Closed += (_, _) => _viewModel.SaveSettings();
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            await _viewModel.InitializeAsync();
        }
    }
}

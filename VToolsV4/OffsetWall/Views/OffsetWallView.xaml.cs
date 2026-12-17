// Project: vtools-core
// Component: Offset Wall
// Purpose: Loads wall offset options when the window opens and saves settings when it closes.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.OffsetWall.ViewModels;

namespace VToolsV4.OffsetWall.Views
{
    public partial class OffsetWallView : Window
    {
        private readonly OffsetWallViewModel _viewModel;

        public OffsetWallView(OffsetWallViewModel viewModel)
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

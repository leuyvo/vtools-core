// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Binds the shade projection window and loads available levels when it opens.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.ShadedOnPlane.ViewModels;

namespace VToolsV4.ShadedOnPlane.Views
{
    public partial class ShadedOnPlaneView : Window
    {
        private readonly ShadedOnPlaneViewModel _viewModel;

        public ShadedOnPlaneView(ShadedOnPlaneViewModel viewModel)
        {
            _viewModel = viewModel;
            InitializeComponent();
            DataContext = viewModel;
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            await _viewModel.InitializeAsync();
        }
    }
}

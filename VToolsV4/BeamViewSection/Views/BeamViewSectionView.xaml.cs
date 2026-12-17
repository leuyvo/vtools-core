// Project: vtools-core
// Component: Section for Beam
// Purpose: Loads section view options when the window opens and saves settings when it closes.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.BeamViewSection.ViewModels;

namespace VToolsV4.BeamViewSection.Views
{
    public partial class BeamViewSectionView : Window
    {
        private readonly BeamViewSectionViewModel _viewModel;

        public BeamViewSectionView(BeamViewSectionViewModel viewModel)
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

// Project: vtools-core
// Component: Mass By Zone
// Purpose: Binds the zone division window and initializes its Revit model options.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Windows;
using VToolsV4.MassByZone.ViewModels;

namespace VToolsV4.MassByZone.Views
{
    public partial class MassByZoneView : Window
    {
        private readonly MassByZoneViewModel _viewModel;

        public MassByZoneView(MassByZoneViewModel viewModel)
        {
            Guard.ThrowIfNull(viewModel);
            _viewModel = viewModel;
            InitializeComponent();
            DataContext = viewModel;
            Loaded += OnLoaded;
            Closed += (_, _) => _viewModel.SaveSettings();
            _viewModel.RequestClose += Close;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            await _viewModel.InitializeAsync();
        }
    }
}

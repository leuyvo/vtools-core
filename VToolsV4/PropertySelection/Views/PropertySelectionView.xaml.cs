// Project: vtools-core
// Component: Property Selection
// Purpose: Binds the selection window and requests values when a parameter is selected.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Windows;
using System.Windows.Controls;
using VToolsV4.PropertySelection.Models;
using VToolsV4.PropertySelection.ViewModels;

namespace VToolsV4.PropertySelection.Views
{
    public partial class PropertySelectionView : Window
    {
        private readonly PropertySelectionViewModel viewModel;

        public PropertySelectionView(PropertySelectionViewModel viewModel)
        {
            this.viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

            InitializeComponent();
            DataContext = viewModel;

            Loaded += OnLoaded;
            viewModel.CloseRequested += OnCloseRequested;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            await viewModel.InitializeAsync();
        }

        private async void ParameterPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count > 0 && e.AddedItems[0] is PropertySelectionParameter parameter)
            {
                await viewModel.LoadValuesAsync(parameter);
            }
        }

        private void OnCloseRequested(object? sender, EventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            Loaded -= OnLoaded;
            viewModel.CloseRequested -= OnCloseRequested;
            base.OnClosed(e);
        }
    }
}

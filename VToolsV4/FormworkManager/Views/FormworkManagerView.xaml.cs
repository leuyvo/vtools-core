// Project: vtools-core
// Component: Formwork Manager
// Purpose: Binds the formwork analysis window and handles its view-specific interactions.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Windows;
using System.Windows.Controls;
using VToolsV4.FormworkManager.Models;
using VToolsV4.FormworkManager.ViewModels;

namespace VToolsV4.FormworkManager.Views
{
    /// <summary>
    /// Interaction logic for FormworkManagerView.xaml
    /// </summary>
    public partial class FormworkManagerView : Window
    {
        public FormworkManagerView(FormworkManagerViewModel viewModel)
        {
            Guard.ThrowIfNull(viewModel);

            InitializeComponent();
            DataContext = viewModel;
        }

        private void DataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not FormworkManagerViewModel viewModel)
            {
                return;
            }

            if (sender is DataGrid { SelectedItem: FormworkItem selectedItem })
            {
                viewModel.SelectedItem = selectedItem;
            }

            if (viewModel.RowSelectedCommand.CanExecute(null))
            {
                viewModel.RowSelectedCommand.Execute(null);
            }
        }
    }
}

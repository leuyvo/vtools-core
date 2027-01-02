// Project: vtools-core
// Component: Catch Changes
// Purpose: Binds the Catch Changes window to its view model.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Windows;
using VToolsV4.CatchChanges.ViewModels;

namespace VToolsV4.CatchChanges.Views
{
    public partial class CatchChangesView : Window
    {
        public CatchChangesView(CatchChangesViewModel viewModel)
        {
            Guard.ThrowIfNull(viewModel);

            InitializeComponent();
            DataContext = viewModel;
            Activated += (_, _) => viewModel.RefreshCurrentModel();
        }
    }
}

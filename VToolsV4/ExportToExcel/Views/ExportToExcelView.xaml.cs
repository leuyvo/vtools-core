// Project: vtools-core
// Component: Export to Excel
// Purpose: Creates and binds the view model for the Excel export window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.ExportToExcel.ViewModels;

namespace VToolsV4.ExportToExcel.Views
{
    public partial class ExportToExcelView : Window
    {
        private readonly ExportToExcelViewModel viewModel;

        public ExportToExcelView(IRevitContext revitContext)
        {
            InitializeComponent();
            viewModel = new ExportToExcelViewModel(revitContext);
            DataContext = viewModel;
            Closed += (_, _) => viewModel.SaveSettings();
        }
    }
}

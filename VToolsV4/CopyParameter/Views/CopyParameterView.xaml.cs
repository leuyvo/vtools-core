// Project: vtools-core
// Component: Copy Parameter
// Purpose: Binds the Copy Parameter window to its view model.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Windows;
using VToolsV4.CopyParameter.ViewModels;

namespace VToolsV4.CopyParameter.Views
{
    public partial class CopyParameterView : Window
    {
        public CopyParameterView(CopyParameterViewModel viewModel)
        {
            Guard.ThrowIfNull(viewModel);

            InitializeComponent();
            DataContext = viewModel;
        }
    }
}

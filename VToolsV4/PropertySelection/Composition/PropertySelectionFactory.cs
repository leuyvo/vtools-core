// Project: vtools-core
// Component: Property Selection
// Purpose: Creates the Property Selection window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.PropertySelection.Infrastructure;
using VToolsV4.PropertySelection.Ports;
using VToolsV4.PropertySelection.ViewModels;
using VToolsV4.PropertySelection.Views;

namespace VToolsV4.PropertySelection.Composition
{
    public static class PropertySelectionFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IPropertySelectionGateway gateway = new PropertySelectionRevitGateway(revitContext);
            var viewModel = new PropertySelectionViewModel(gateway);
            return new PropertySelectionView(viewModel);
        }
    }
}

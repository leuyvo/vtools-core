// Project: vtools-core
// Component: Grid Get
// Purpose: Creates the Grid Get window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.GridGet.Infrastructure;
using VToolsV4.GridGet.Ports;
using VToolsV4.GridGet.Services;
using VToolsV4.GridGet.ViewModels;
using VToolsV4.GridGet.Views;

namespace VToolsV4.GridGet.Composition
{
    public static class GridGetFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IGridGetGateway gateway = new RevitGridGetGateway(revitContext);
            IGridGetSettingsStore settingsStore = new GridGetSettingsStore(revitContext.GetRevitVersion());
            GridGetViewModel viewModel = new(gateway, settingsStore);
            return new GridGetView(viewModel);
        }
    }
}

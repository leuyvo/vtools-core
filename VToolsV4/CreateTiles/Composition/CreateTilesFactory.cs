// Project: vtools-core
// Component: Create Tiles
// Purpose: Creates the Create Tiles window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.CreateTiles.Infrastructure;
using VToolsV4.CreateTiles.Ports;
using VToolsV4.CreateTiles.Services;
using VToolsV4.CreateTiles.ViewModels;
using VToolsV4.CreateTiles.Views;

namespace VToolsV4.CreateTiles.Composition
{
    public static class CreateTilesFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            ICreateTilesGateway gateway = new RevitCreateTilesGateway(revitContext);
            ICreateTilesSettingsStore settingsStore = new CreateTilesSettingsStore(revitContext.GetRevitVersion());
            CreateTilesViewModel viewModel = new(gateway, settingsStore);
            return new CreateTilesView(viewModel);
        }
    }
}

// Project: vtools-core
// Component: Offset Wall
// Purpose: Creates the Offset Wall window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.OffsetWall.Infrastructure;
using VToolsV4.OffsetWall.Ports;
using VToolsV4.OffsetWall.Services;
using VToolsV4.OffsetWall.ViewModels;
using VToolsV4.OffsetWall.Views;

namespace VToolsV4.OffsetWall.Composition
{
    public static class OffsetWallFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IOffsetWallGateway gateway = new RevitOffsetWallGateway(revitContext);
            IOffsetWallSettingsStore settingsStore = new OffsetWallSettingsStore(revitContext.GetRevitVersion());
            OffsetWallViewModel viewModel = new(gateway, settingsStore);
            return new OffsetWallView(viewModel);
        }
    }
}

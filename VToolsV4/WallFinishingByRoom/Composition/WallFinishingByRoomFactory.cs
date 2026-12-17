// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Creates the Wall Finishing By Room window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.WallFinishingByRoom.Infrastructure;
using VToolsV4.WallFinishingByRoom.Ports;
using VToolsV4.WallFinishingByRoom.Services;
using VToolsV4.WallFinishingByRoom.ViewModels;
using VToolsV4.WallFinishingByRoom.Views;

namespace VToolsV4.WallFinishingByRoom.Composition
{
    public static class WallFinishingByRoomFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IWallFinishingByRoomGateway gateway = new RevitWallFinishingByRoomGateway(revitContext);
            IWallFinishingSettingsStore settingsStore = new WallFinishingSettingsStore(revitContext.GetRevitVersion());
            WallFinishingByRoomViewModel viewModel = new(gateway, settingsStore);
            return new WallFinishingByRoomView(viewModel);
        }
    }
}

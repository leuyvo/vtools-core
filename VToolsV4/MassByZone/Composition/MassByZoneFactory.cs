// Project: vtools-core
// Component: Mass By Zone
// Purpose: Creates the Mass By Zone window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.MassByZone.Infrastructure;
using VToolsV4.MassByZone.Ports;
using VToolsV4.MassByZone.Services;
using VToolsV4.MassByZone.ViewModels;
using VToolsV4.MassByZone.Views;

namespace VToolsV4.MassByZone.Composition
{
    public static class MassByZoneFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IMassByZoneGateway gateway = new MassByZoneRevitGateway(revitContext);
            IMassByZoneSettingsStore settingsStore = new MassByZoneSettingsStore(revitContext.GetRevitVersion());
            var viewModel = new MassByZoneViewModel(gateway, settingsStore);

            return new MassByZoneView(viewModel);
        }
    }
}

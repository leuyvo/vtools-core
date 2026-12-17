// Project: vtools-core
// Component: Excavation
// Purpose: Creates the Excavation window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.Core;
using VToolsV4.Excavation.Infrastructure;
using VToolsV4.Excavation.Ports;
using VToolsV4.Excavation.Services;
using VToolsV4.Excavation.ViewModels;
using VToolsV4.Excavation.Views;

namespace VToolsV4.Excavation.Composition
{
    public static class ExcavationFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IExcavationGateway gateway = new RevitExcavationGateway(revitContext);
            IExcavationSettingsStore settingsStore = new ExcavationSettingsStore(revitContext.GetRevitVersion());
            ExcavationViewModel viewModel = new(gateway, settingsStore);
            return new ExcavationView(viewModel);
        }
    }
}

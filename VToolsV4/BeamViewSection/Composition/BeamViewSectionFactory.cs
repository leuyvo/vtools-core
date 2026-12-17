// Project: vtools-core
// Component: Section for Beam
// Purpose: Creates the Section for Beam window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.BeamViewSection.Infrastructure;
using VToolsV4.BeamViewSection.Ports;
using VToolsV4.BeamViewSection.Services;
using VToolsV4.BeamViewSection.ViewModels;
using VToolsV4.BeamViewSection.Views;
using VToolsV4.Core;

namespace VToolsV4.BeamViewSection.Composition
{
    public static class BeamViewSectionFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            IBeamViewSectionGateway gateway = new RevitBeamViewSectionGateway(revitContext);
            IBeamViewSectionSettingsStore settingsStore = new BeamViewSectionSettingsStore(revitContext.GetRevitVersion());
            BeamViewSectionViewModel viewModel = new(gateway, settingsStore);
            return new BeamViewSectionView(viewModel);
        }
    }
}

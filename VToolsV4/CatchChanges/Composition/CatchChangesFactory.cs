// Project: vtools-core
// Component: Catch Changes
// Purpose: Creates the Catch Changes window and wires its dependencies.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.CatchChanges.Infrastructure;
using VToolsV4.CatchChanges.Ports;
using VToolsV4.CatchChanges.Services;
using VToolsV4.CatchChanges.ViewModels;
using VToolsV4.CatchChanges.Views;
using VToolsV4.Core;

namespace VToolsV4.CatchChanges.Composition
{
    public static class CatchChangesFactory
    {
        public static Window CreateWindow(IRevitContext revitContext)
        {
            ICatchChangesGateway gateway = new RevitCatchChangesGateway(revitContext);
            ICatchChangesSnapshotStore snapshotStore = new CatchChangesSnapshotStore();
            ICatchChangesReportExporter reportExporter = new CatchChangesReportExporter();
            CatchChangesViewModel viewModel = new(gateway, snapshotStore, reportExporter);
            return new CatchChangesView(viewModel);
        }
    }
}

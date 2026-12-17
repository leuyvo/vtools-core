// Project: vtools-core
// Component: Section for Beam
// Purpose: Opens the Section for Beam window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.BeamViewSection.Composition;
using VToolsV4.Core;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class BeamViewSectionCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return BeamViewSectionFactory.CreateWindow(RevitContext!);
        }
    }
}

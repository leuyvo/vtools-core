// Project: vtools-core
// Component: Excavation
// Purpose: Opens the Excavation window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.Excavation.Composition;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class ExcavationCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return ExcavationFactory.CreateWindow(RevitContext!);
        }
    }
}

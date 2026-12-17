// Project: vtools-core
// Component: Property Selection
// Purpose: Opens the Property Selection window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.PropertySelection.Composition;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class PropertySelectionCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return PropertySelectionFactory.CreateWindow(RevitContext!);
        }
    }
}

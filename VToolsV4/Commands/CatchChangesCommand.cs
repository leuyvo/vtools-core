// Project: vtools-core
// Component: Catch Changes
// Purpose: Opens the Catch Changes window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.CatchChanges.Composition;
using VToolsV4.Core;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class CatchChangesCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return CatchChangesFactory.CreateWindow(RevitContext!);
        }
    }
}

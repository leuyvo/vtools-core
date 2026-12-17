// Project: vtools-core
// Component: Grid Get
// Purpose: Opens the Grid Get window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.GridGet.Composition;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class GridGetCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return GridGetFactory.CreateWindow(RevitContext!);
        }
    }
}

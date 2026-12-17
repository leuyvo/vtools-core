// Project: vtools-core
// Component: Create Tiles
// Purpose: Opens the Create Tiles window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.CreateTiles.Composition;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class CreateTilesCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return CreateTilesFactory.CreateWindow(RevitContext!);
        }
    }
}

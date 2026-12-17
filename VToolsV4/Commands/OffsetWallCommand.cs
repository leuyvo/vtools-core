// Project: vtools-core
// Component: Offset Wall
// Purpose: Opens the Offset Wall window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.OffsetWall.Composition;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class OffsetWallCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return OffsetWallFactory.CreateWindow(RevitContext!);
        }
    }
}

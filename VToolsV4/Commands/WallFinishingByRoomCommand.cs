// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Opens the Wall Finishing By Room window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.WallFinishingByRoom.Composition;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class WallFinishingByRoomCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return WallFinishingByRoomFactory.CreateWindow(RevitContext!);
        }
    }
}

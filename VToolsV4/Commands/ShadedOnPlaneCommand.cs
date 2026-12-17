// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Opens the Shaded On Plane window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.ShadedOnPlane.Composition;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class ShadedOnPlaneCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return ShadedOnPlaneFactory.CreateWindow(RevitContext!);
        }
    }
}

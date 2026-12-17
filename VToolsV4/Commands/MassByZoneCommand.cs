// Project: vtools-core
// Component: Mass By Zone
// Purpose: Opens the Mass By Zone window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.MassByZone.Composition;

namespace VToolsV4.Commands
{
    /// <summary>
    /// External Command for Mass By Zone tool.
    /// Divides elements from Revit linked files by mass zones.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class MassByZoneCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return MassByZoneFactory.CreateWindow(RevitContext!);
        }
    }
}

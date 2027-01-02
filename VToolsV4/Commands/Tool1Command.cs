// Project: vtools-core
// Component: Tool1 sample
// Purpose: Opens the Tool1 sample window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

#if DEBUG
using System.Windows;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using VToolsV4.Core;
using VToolsV4.Tool1.Views;

namespace VToolsV4.Commands
{
    /// <summary>
    /// External Command for Tool 1
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class Tool1Command : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return new Tool1View(RevitContext!);
        }
    }
}
#endif

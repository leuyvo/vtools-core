// Project: vtools-core
// Component: Export to Excel
// Purpose: Opens the Export to Excel window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.ExportToExcel.Views;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class ExportToExcelCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return new ExportToExcelView(RevitContext!);
        }
    }
}

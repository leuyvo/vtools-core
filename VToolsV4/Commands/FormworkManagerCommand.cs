// Project: vtools-core
// Component: Formwork Manager
// Purpose: Opens the Formwork Manager window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.FormworkManager.Composition;

namespace VToolsV4.Commands
{
    /// <summary>
    /// External Command for Formwork Manager.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class FormworkManagerCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return FormworkManagerFactory.CreateWindow(RevitContext!);
        }
    }
}

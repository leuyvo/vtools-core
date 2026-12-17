// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Opens the Modelling Formwork window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.ModellingFormwork.Composition;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class ModellingFormworkCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return ModellingFormworkFactory.CreateWindow(RevitContext!);
        }
    }
}

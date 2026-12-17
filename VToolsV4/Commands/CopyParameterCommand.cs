// Project: vtools-core
// Component: Copy Parameter
// Purpose: Opens the Copy Parameter window from a Revit external command.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.CopyParameter.Composition;

namespace VToolsV4.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class CopyParameterCommand : BaseCommand
    {
        protected override Window CreateWindow()
        {
            return CopyParameterFactory.CreateWindow(RevitContext!);
        }
    }
}

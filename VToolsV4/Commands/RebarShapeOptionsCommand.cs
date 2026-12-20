using Autodesk.Revit.Attributes;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.RebarShopDrawing.Composition;

namespace VToolsV4.Commands;
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class RebarShapeOptionsCommand : BaseCommand
{
    protected override Window CreateWindow() => RebarShopDrawingFactory.Shape(RevitContext!);
}


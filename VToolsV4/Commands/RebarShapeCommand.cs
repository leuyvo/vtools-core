using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using VToolsV4.Core.Logging;
using VToolsV4.RebarShopDrawing.Composition;

namespace VToolsV4.Commands;
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class RebarShapeCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        try
        {
            if (RebarShopDrawingFactory.ShapePlacement(commandData.Application).TryPlace())
                return Result.Succeeded;

            return new RebarShapeOptionsCommand().Execute(commandData, ref message, elements);
        }
        catch (Exception ex)
        {
            LogManagerProvider.Current.Error(LogFeatures.RebarShopDrawing, "Rebar Shape: ribbon command failed.", ex);
            message = ex.Message;
            return Result.Failed;
        }
    }
}


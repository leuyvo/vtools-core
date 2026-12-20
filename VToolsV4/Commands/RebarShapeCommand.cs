using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using VToolsV4.RebarShopDrawing.Infrastructure;
using VToolsV4.RebarShopDrawing.Models;
using VToolsV4.RebarShopDrawing.Services;

namespace VToolsV4.Commands;
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public sealed class RebarShapeCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        try
        {
            var app = commandData.Application;
            var settings = new RebarShopDrawingSettingsStore(app.Application.VersionNumber).Load<ShapeSettings>();
            if (settings.OneClick && app.ActiveUIDocument != null &&
                RevitRebarShapeGateway.Valid(settings, RevitRebarShapeGateway.ReadOptions(app.ActiveUIDocument.Document)))
            {
                RevitRebarShapeGateway.Place(app.ActiveUIDocument, settings);
                return Result.Succeeded;
            }
            return new RebarShapeOptionsCommand().Execute(commandData, ref message, elements);
        }
        catch (Exception ex) { message = ex.Message; return Result.Failed; }
    }
}


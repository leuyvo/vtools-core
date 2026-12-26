using Autodesk.Revit.UI;
using VToolsV4.RebarShopDrawing.Models;
using VToolsV4.RebarShopDrawing.Ports;

namespace VToolsV4.RebarShopDrawing.Infrastructure;

// These calls run synchronously inside the ribbon command's Revit API context.
internal sealed class RevitRebarShapePlacement(UIApplication app) : IRebarShapePlacement
{
    public ShapeOptions? ReadActiveOptions() => app.ActiveUIDocument is { } ui
        ? RevitRebarShapeGateway.ReadOptions(ui.Document)
        : null;

    public void Place(ShapeSettings settings) => RevitRebarShapeGateway.Place(app.ActiveUIDocument, settings);
}

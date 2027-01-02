using Autodesk.Revit.UI;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.RebarShopDrawing.Infrastructure;
using VToolsV4.RebarShopDrawing.Services;
using VToolsV4.RebarShopDrawing.ViewModels;
using VToolsV4.RebarShopDrawing.Views;

namespace VToolsV4.RebarShopDrawing.Composition;
public static class RebarShopDrawingFactory
{
    internal static RebarShapeUseCase ShapePlacement(UIApplication app) =>
        new(new RevitRebarShapePlacement(app), new RebarShopDrawingSettingsStore(app.Application.VersionNumber));

    public static Window Shape(IRevitContext context) => new RebarShapeView(new RebarShapeViewModel(
        new RevitRebarShapeGateway(context), new RebarShopDrawingSettingsStore(context.GetRevitVersion())));
    public static Window Image(IRevitContext context) => new RebarImageView(new RebarImageViewModel(
        new RevitRebarImageGateway(context), new RebarShopDrawingSettingsStore(context.GetRevitVersion())));
}


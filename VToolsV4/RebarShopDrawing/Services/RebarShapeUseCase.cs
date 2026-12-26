using VToolsV4.RebarShopDrawing.Models;
using VToolsV4.RebarShopDrawing.Ports;

namespace VToolsV4.RebarShopDrawing.Services;

internal sealed class RebarShapeUseCase(IRebarShapePlacement placement, IRebarShopDrawingSettingsStore store)
{
    public bool TryPlace()
    {
        var settings = store.Load<ShapeSettings>();
        if (!settings.OneClick || placement.ReadActiveOptions() is not { } options ||
            !RebarShapeValidator.IsValid(settings, options))
            return false;

        placement.Place(settings);
        return true;
    }
}

using VToolsV4.RebarShopDrawing.Models;

namespace VToolsV4.RebarShopDrawing.Ports;

internal interface IRebarShapePlacement
{
    ShapeOptions? ReadActiveOptions();
    void Place(ShapeSettings settings);
}

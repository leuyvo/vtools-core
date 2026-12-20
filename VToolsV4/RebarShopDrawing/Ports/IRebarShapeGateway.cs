using VToolsV4.Core._Class;
using System.Threading.Tasks;
using VToolsV4.RebarShopDrawing.Models;

namespace VToolsV4.RebarShopDrawing.Ports;
public interface IRebarShapeGateway
{
    Task<ShapeOptions> LoadAsync();
    Task<ExecutorResult<bool>> PlaceAsync(ShapeSettings settings);
}


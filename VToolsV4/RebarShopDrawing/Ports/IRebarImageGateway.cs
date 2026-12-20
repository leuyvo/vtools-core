using VToolsV4.Core._Class;
using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core.ViewModels;
using VToolsV4.RebarShopDrawing.Models;

namespace VToolsV4.RebarShopDrawing.Ports;
public interface IRebarImageGateway
{
    Task<IReadOnlyList<HostCategory>> CategoriesAsync();
    Task<ImageSelection> SelectAsync(RebarSelectionMode mode, IReadOnlyList<long> categories, ImageSettings settings, string folder);
    Task<IReadOnlyList<ImageRow>> RefreshAsync(IReadOnlyList<ImageRow> rows, ImageSettings settings, string folder);
    Task<ExecutorResult<IReadOnlyList<ImageRow>>> RunAsync(ImageOperation operation, IReadOnlyList<ImageRow> rows,
        ImageSettings settings, string folder, ProgressViewModel progress);
}


using VToolsV4.Core._Class;
using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.RebarShopDrawing.Models;

namespace VToolsV4.RebarShopDrawing.Ports;
public interface IRebarImageGateway
{
    Task<IReadOnlyList<HostCategory>> CategoriesAsync();
    // Returns null when the user cancels interactive selection.
    Task<ImageSelection?> SelectAsync(RebarSelectionMode mode, IReadOnlyList<long> categories, ImageSettings settings, string folder);
    Task<IReadOnlyList<ImageRow>> ReadParameterValuesAsync(IReadOnlyList<ImageRow> rows, IReadOnlyList<string> columns);
    Task<ExecutorResult<IReadOnlyList<ImageRow>>> RunAsync(ImageOperation operation, IReadOnlyList<ImageRow> rows,
        ImageSettings settings, string folder, IRebarImageProgress progress);
}


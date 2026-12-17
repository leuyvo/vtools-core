// Project: vtools-core
// Component: Grid Get
// Purpose: Defines grid summary, element selection, and grid location update operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.GridGet.Models;

namespace VToolsV4.GridGet.Ports
{
    public interface IGridGetGateway
    {
        bool HasActiveDocument();
        Task<ExecutorResult<GridGetGridSummary>> GetGridSummaryAsync();
        Task<ExecutorResult<IReadOnlyList<GridGetElementItem>>> GetSelectedElementsAsync(IReadOnlyCollection<string> existingUniqueIds);
        Task<ExecutorResult<IReadOnlyList<GridGetElementItem>>> PickElementsAsync(
            IReadOnlyCollection<string> existingUniqueIds,
            IReadOnlyCollection<long> currentElementIds
        );
        Task<ExecutorResult<GridGetRunResult>> RunAsync(
            IReadOnlyList<GridGetElementItem> elements,
            GridGetSettings settings
        );
        Task ShowElementsAsync(IReadOnlyCollection<long> elementIds);
    }
}

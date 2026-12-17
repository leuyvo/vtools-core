// Project: vtools-core
// Component: Export to Excel
// Purpose: Defines Revit operations for selecting and reading schedule and element export data.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.ExportToExcel.Models;

namespace VToolsV4.ExportToExcel.Ports
{
    public interface IExportToExcelGateway
    {
        IRevitContext Context { get; }

        Task<ExecutorResult<IReadOnlyList<ScheduleExportItem>>> GetSchedulesAsync();

        Task<ExecutorResult<IReadOnlyList<ExportSchedule>>> BuildSchedulesExportAsync(
            IReadOnlyList<long> scheduleIds
        );

        Task<ExecutorResult<ElementSelectionResult>> GetCurrentSelectedElementsAsync();

        Task<ExecutorResult<ElementSelectionResult>> PickElementsAsync(
            IReadOnlyList<long> currentSelectionIds
        );

        Task<ExecutorResult<IReadOnlyList<ExportSchedule>>> BuildElementsExportAsync(
            IReadOnlyList<string> elementUniqueIds,
            IReadOnlyList<ParameterExportItem> parameters,
            bool includeElementId
        );
    }
}

// Project: vtools-core
// Component: Catch Changes
// Purpose: Defines how model comparison results are exported to a report file.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.CatchChanges.Models;

namespace VToolsV4.CatchChanges.Ports
{
    public interface ICatchChangesReportExporter
    {
        Task ExportAsync(IReadOnlyList<ReportElementItem> reportElements, string filePath);
    }
}

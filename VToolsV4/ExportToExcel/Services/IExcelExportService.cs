// Project: vtools-core
// Component: Export to Excel
// Purpose: Defines the workbook-writing service for exported data.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using VToolsV4.ExportToExcel.Models;

namespace VToolsV4.ExportToExcel.Services
{
    public interface IExcelExportService
    {
        int Export(IReadOnlyList<ExportSchedule> exportSchedules, string saveFilePath, ExportToExcelSettings settings);
    }
}

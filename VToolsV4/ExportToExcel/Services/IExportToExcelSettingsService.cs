// Project: vtools-core
// Component: Export to Excel
// Purpose: Defines operations for loading and saving Excel export preferences.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.ExportToExcel.Models;

namespace VToolsV4.ExportToExcel.Services
{
    public interface IExportToExcelSettingsService
    {
        ExportToExcelSettings Load();
        void Save(ExportToExcelSettings settings);
    }
}

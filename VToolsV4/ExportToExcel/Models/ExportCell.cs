// Project: vtools-core
// Component: Export to Excel
// Purpose: Stores a cell value, export data type, and read-only flag.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.ExportToExcel.Models
{
    public sealed class ExportCell(ExportCellType cellType, string value, bool isReadOnly = false)
    {
        public string Value { get; } = value;
        public ExportCellType CellType { get; } = cellType;
        public bool IsReadOnly { get; } = isReadOnly;
    }
}

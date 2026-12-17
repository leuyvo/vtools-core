// Project: vtools-core
// Component: Export to Excel
// Purpose: Identifies an element and its category for export.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.ExportToExcel.Models
{
    public sealed class ElementExportItem(
        string uniqueId,
        long elementId,
        string name,
        string categoryName
    )
    {
        public string UniqueId { get; } = uniqueId;
        public long ElementId { get; } = elementId;
        public string Name { get; } = name;
        public string CategoryName { get; } = categoryName;
    }
}

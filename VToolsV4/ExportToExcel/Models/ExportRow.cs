// Project: vtools-core
// Component: Export to Excel
// Purpose: Groups exported cells and identifies their source Revit element.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.ExportToExcel.Models
{
    public sealed class ExportRow(string uniqueId, long elementId)
    {
        public string UniqueId { get; } = uniqueId;
        public long ElementId { get; } = elementId;
        public IList<ExportCell> Cells { get; } = [];
    }
}

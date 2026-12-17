// Project: vtools-core
// Component: Export to Excel
// Purpose: Returns selected elements and their available export parameters.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.ExportToExcel.Models
{
    public sealed class ElementSelectionResult
    {
        public IReadOnlyList<ElementExportItem> Elements { get; init; } = [];
        public IReadOnlyList<ParameterExportItem> Parameters { get; init; } = [];
    }
}

// Project: vtools-core
// Component: Grid Get
// Purpose: Summarizes updated and failed elements, refreshed selections, and report entries.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.GridGet.Models
{
    public sealed class GridGetRunResult
    {
        public int TotalElements { get; init; }
        public int ProcessedElements { get; init; }
        public int UpdatedElements { get; init; }
        public int FailedElements { get; init; }
        public bool WasCanceled { get; init; }
        public string StatusMessage { get; init; } = string.Empty;
        public IReadOnlyList<GridGetElementItem> RefreshedElements { get; init; } = [];
        public IReadOnlyList<GridGetReportItem> Reports { get; init; } = [];
    }
}

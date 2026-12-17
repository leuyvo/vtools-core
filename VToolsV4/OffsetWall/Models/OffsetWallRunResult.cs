// Project: vtools-core
// Component: Offset Wall
// Purpose: Summarizes processed and updated walls, refreshed selections, and report entries.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.OffsetWall.Models
{
    public sealed class OffsetWallRunResult
    {
        public int TotalElements { get; set; }
        public int ProcessedElements { get; set; }
        public int UpdatedElements { get; set; }
        public bool IsCanceled { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public IReadOnlyList<OffsetWallElementItem> RefreshedWalls { get; set; } = [];
        public List<OffsetWallReportItem> Reports { get; } = [];
    }
}

// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Summarizes processed rooms, created walls, refreshed room entries, and reports.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.WallFinishingByRoom.Models
{
    public sealed class WallFinishingRunResult
    {
        public int ProcessedRooms { get; set; }
        public int CreatedWalls { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public IReadOnlyList<WallFinishingRoomItem> RefreshedRooms { get; set; } = [];
        public IReadOnlyList<WallFinishingReportItem> Reports { get; set; } = [];
    }
}

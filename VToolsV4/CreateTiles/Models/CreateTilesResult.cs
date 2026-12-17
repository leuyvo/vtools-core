// Project: vtools-core
// Component: Create Tiles
// Purpose: Summarizes tile analysis and creation counts alongside report entries.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.CreateTiles.Models
{
    public sealed class CreateTilesResult
    {
        public int TotalElements { get; set; }
        public int ValidElements { get; set; }
        public int AnalyzedElements { get; set; }
        public int AnalyzedTiles { get; set; }
        public int CreatedTileTypes { get; set; }
        public int CreatedTiles { get; set; }
        public IReadOnlyList<TileReportItem> Reports { get; set; } = [];
    }
}

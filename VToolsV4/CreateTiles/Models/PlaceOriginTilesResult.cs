// Project: vtools-core
// Component: Create Tiles
// Purpose: Returns placed positioning tiles and the updated room or floor entries.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.CreateTiles.Models
{
    public sealed class PlaceOriginTilesResult
    {
        public int PlacedCount { get; set; }
        public IReadOnlyList<RoomFloorItem> UpdatedItems { get; init; } = [];
        public IReadOnlyList<TileElementItem> CreatedTileItems { get; init; } = [];
        public string Message { get; init; } = string.Empty;
    }
}

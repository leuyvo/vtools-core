// Project: vtools-core
// Component: Create Tiles
// Purpose: Groups the available tile families and types for selection.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.CreateTiles.Models
{
    public sealed record TileFamilyCatalog(
        IReadOnlyList<TileFamilyInfo> Families,
        IReadOnlyList<TileTypeInfo> Types
    );
}

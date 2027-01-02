// Project: vtools-core
// Component: Create Tiles
// Purpose: Provides a tile type's identity, parent family, and display dimensions.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.CreateTiles.Models
{
    public sealed record TileTypeInfo(long Id, long FamilyId, string Name, string Dimension)
    {
        public string Thickness { get; init; } = string.Empty;
        public string JointWidth { get; init; } = string.Empty;
    }
}

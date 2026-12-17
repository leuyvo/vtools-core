// Project: vtools-core
// Component: Create Tiles
// Purpose: Stores tile stagger and height range settings.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.CreateTiles.Models
{
    public sealed class TileSettings
    {
        public int StaggeredValue { get; set; }
        public double FromHeight { get; set; } = -1;
        public double ToHeight { get; set; } = -1;

        public TileSettings Clone()
        {
            return new TileSettings
            {
                StaggeredValue = StaggeredValue,
                FromHeight = FromHeight,
                ToHeight = ToHeight
            };
        }
    }
}

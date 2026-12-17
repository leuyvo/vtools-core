// Project: vtools-core
// Component: Grid Get
// Purpose: Stores the distance threshold used in grid location calculations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.GridGet.Models
{
    public sealed class GridGetSettings
    {
        public double IgnoreDistanceMm { get; set; } = 100;
    }
}

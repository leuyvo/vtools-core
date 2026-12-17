// Project: vtools-core
// Component: Grid Get
// Purpose: Summarizes the grids found in the two principal directions.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.GridGet.Models
{
    public sealed class GridGetGridSummary
    {
        public int TotalGridCount { get; init; }
        public int FirstAxisGridCount { get; init; }
        public int SecondAxisGridCount { get; init; }
        public bool CanCalculate => FirstAxisGridCount > 0 && SecondAxisGridCount > 0;

        public string StatusMessage
        {
            get
            {
                if (TotalGridCount == 0)
                {
                    return Translate("GridGet_NoStraightGrids");
                }

                if (!CanCalculate)
                {
                    return $"Loaded {TotalGridCount} straight grid(s), but two grid directions are required.";
                }

                return $"Loaded {TotalGridCount} straight grid(s) across two directions.";
            }
        }
    }
}

// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Defines geometry tolerances, minimum boundary length, and unit conversions.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.WallFinishingByRoom.Models
{
    public static class WallFinishingConstants
    {
        public const string ToolName = "WallFinishingByRoom";
        public const double FeetToMillimeters = 304.8;
        public const double SquareFeetToSquareMeters = 0.3048 * 0.3048;
        public const double GeometryTolerance = 1e-9;
        public const double MinimumBoundaryLengthFeet = 0.8 / FeetToMillimeters;
    }
}

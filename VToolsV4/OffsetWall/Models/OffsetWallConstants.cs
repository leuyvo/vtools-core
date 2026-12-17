// Project: vtools-core
// Component: Offset Wall
// Purpose: Defines wall offset geometry tolerances and unit conversion constants.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.OffsetWall.Models
{
    public static class OffsetWallConstants
    {
        public const string ToolName = "OffsetWall";
        public const double GeometryTolerance = 1e-9;
        public const double BoundingBoxTolerance = 1e-3;
        public const double DeepCheckVolumeTolerance = 1e-3;
        internal const double MillimetersPerFoot = 304.8;
    }
}

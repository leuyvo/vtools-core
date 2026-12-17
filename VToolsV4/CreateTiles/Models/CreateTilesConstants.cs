// Project: vtools-core
// Component: Create Tiles
// Purpose: Defines tile family parameters, storage schema identifiers, and geometry limits.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;

namespace VToolsV4.CreateTiles.Models
{
    public static class CreateTilesConstants
    {
        public const string ToolName = "CreateTiles";
        public const string DisplayName = "Create Tiles";
        public const string DirectShapeApplicationId = "LUVR_v3_Create_Tiles";
        public const string DirectShapeTypePrefix = "LUV_Tile_";
        public const string SharedParameterGroupName = "LUV_Tile";
        public const string SchemaName = "LUVR_Create_Tiles";
        public static readonly Guid SchemaGuid = Guid.Parse("5F935EFD-76D2-4E18-A036-26FB55F10490");
        public const string VendorId = "LUVR";

        public const string ParameterTileArea = "LUV.Tile_Area";
        public const string ParameterTileDimension = "LUV.Tile_Dimension";
        public const string ParameterTileHost = "LUV.Tile_Host";
        public const string ParameterTileRoom = "LUV.Tile_Room";
        public const string ParameterTileIsFull = "LUV.Tile_Is_Full";

        public const string TypeWidth = "Width";
        public const string TypeHeight = "Height";
        public const string TypeThickness = "Thickness";
        public const string TypeJointWidth = "Joint Width";
        public const string TypeMaterial = "Material";

        public const double FeetToMillimeters = 304.8;
        public const double MillimetersToFeet = 1.0 / FeetToMillimeters;
        public const double SolidTolerance = 1e-9;
        public const int MaxGeneratedTilesPerPositioningTile = 10000;
    }
}

// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Stores wall types, height modes, join preferences, and parameter mappings.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.WallFinishingByRoom.Models
{
    public sealed class WallFinishingSettings
    {
        public WallFinishingHeightMode HeightMode { get; set; } = WallFinishingHeightMode.Custom;
        public double CustomHeightMillimeters { get; set; } = 2600;
        public bool Disjoin { get; set; } = true;
        public bool JoinToHost { get; set; } = true;
        public bool RoomBounding { get; set; }
        public long ArchitecturalWallTypeId { get; set; }
        public string ArchitecturalWallTypeName { get; set; } = string.Empty;
        public long StructuralWallTypeId { get; set; }
        public string StructuralWallTypeName { get; set; } = string.Empty;
        public List<WallFinishingParameterPairSetting> ParameterPairs { get; set; } = [];

        public WallFinishingSettings Clone()
        {
            return new WallFinishingSettings
            {
                HeightMode = HeightMode,
                CustomHeightMillimeters = CustomHeightMillimeters,
                Disjoin = Disjoin,
                JoinToHost = JoinToHost,
                RoomBounding = RoomBounding,
                ArchitecturalWallTypeId = ArchitecturalWallTypeId,
                ArchitecturalWallTypeName = ArchitecturalWallTypeName,
                StructuralWallTypeId = StructuralWallTypeId,
                StructuralWallTypeName = StructuralWallTypeName,
                ParameterPairs = [.. ParameterPairs]
            };
        }
    }
}

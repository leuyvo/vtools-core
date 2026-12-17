// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Stores room-to-wall parameter mappings by parameter name.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.WallFinishingByRoom.Models
{
    public sealed class WallFinishingParameterPairSetting
    {
        public string RoomParameterName { get; set; } = string.Empty;
        public string WallParameterName { get; set; } = string.Empty;
    }
}

// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Provides available finish wall types and room and wall parameters.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.WallFinishingByRoom.Models
{
    public sealed class WallFinishingStartupData
    {
        public WallFinishingStartupData(
            IReadOnlyList<WallFinishingWallTypeItem> wallTypes,
            IReadOnlyList<WallFinishingParameterItem> roomParameters,
            IReadOnlyList<WallFinishingParameterItem> wallParameters)
        {
            WallTypes = wallTypes;
            RoomParameters = roomParameters;
            WallParameters = wallParameters;
        }

        public IReadOnlyList<WallFinishingWallTypeItem> WallTypes { get; }
        public IReadOnlyList<WallFinishingParameterItem> RoomParameters { get; }
        public IReadOnlyList<WallFinishingParameterItem> WallParameters { get; }
    }
}

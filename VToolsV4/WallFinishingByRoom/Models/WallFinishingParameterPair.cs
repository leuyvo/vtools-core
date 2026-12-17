// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Links the selected room parameter to the destination finish wall parameter.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.WallFinishingByRoom.Models
{
    public sealed class WallFinishingParameterPair
    {
        public WallFinishingParameterPair(
            WallFinishingParameterItem roomParameter,
            WallFinishingParameterItem wallParameter)
        {
            RoomParameter = roomParameter;
            WallParameter = wallParameter;
        }

        public WallFinishingParameterItem RoomParameter { get; }
        public WallFinishingParameterItem WallParameter { get; }
        public string DisplayText => $"{RoomParameter.Name} => {WallParameter.Name}";
    }
}

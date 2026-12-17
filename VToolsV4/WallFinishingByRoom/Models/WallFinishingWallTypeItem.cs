// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Provides a finish wall type's ID, name, and width.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.WallFinishingByRoom.Models
{
    public sealed class WallFinishingWallTypeItem
    {
        public WallFinishingWallTypeItem(long id, string name, double widthFeet)
        {
            Id = id;
            Name = name;
            WidthFeet = widthFeet;
        }

        public long Id { get; }
        public string Name { get; }
        public double WidthFeet { get; }
        public string WidthDisplay => $"{WidthFeet * WallFinishingConstants.FeetToMillimeters:F0} mm";
    }
}

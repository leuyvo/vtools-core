// Project: vtools-core
// Component: Offset Wall
// Purpose: Identifies a wall and carries its level and current top offset.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.OffsetWall.Models
{
    public sealed class OffsetWallElementItem
    {
        public OffsetWallElementItem(
            long elementId,
            string uniqueId,
            string name,
            string levelName,
            string topOffset,
            string categoryName)
        {
            ElementId = elementId;
            UniqueId = uniqueId;
            Name = name;
            LevelName = levelName;
            TopOffset = topOffset;
            CategoryName = categoryName;
        }

        public long ElementId { get; }
        public string UniqueId { get; }
        public string Name { get; }
        public string LevelName { get; }
        public string TopOffset { get; }
        public string CategoryName { get; }
    }
}

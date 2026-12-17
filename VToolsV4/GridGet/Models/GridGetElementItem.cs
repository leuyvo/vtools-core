// Project: vtools-core
// Component: Grid Get
// Purpose: Identifies a model element and stores its grid location text.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.GridGet.Models
{
    public sealed class GridGetElementItem
    {
        public GridGetElementItem(
            string uniqueId,
            long elementId,
            string name,
            string categoryName,
            string gridLocation = ""
        )
        {
            UniqueId = uniqueId;
            ElementId = elementId;
            Name = name;
            CategoryName = categoryName;
            GridLocation = gridLocation;
        }

        public string UniqueId { get; }
        public long ElementId { get; }
        public string Name { get; }
        public string CategoryName { get; }
        public string GridLocation { get; }
    }
}

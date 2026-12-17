// Project: vtools-core
// Component: Excavation
// Purpose: Identifies a selectable terrain or zone element and its category.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.Excavation.Models
{
    public sealed class ExcavationElementItem
    {
        public ExcavationElementItem(long elementId, string uniqueId, string name, string categoryName)
        {
            ElementId = elementId;
            UniqueId = uniqueId;
            Name = name;
            CategoryName = categoryName;
        }

        public long ElementId { get; }
        public string UniqueId { get; }
        public string Name { get; }
        public string CategoryName { get; }
    }
}

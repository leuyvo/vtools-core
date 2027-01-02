// Project: vtools-core
// Component: Grid Get
// Purpose: Identifies a model element and stores its grid location and measured distance.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.GridGet.Models
{
    public sealed class GridGetElementItem
    {
        public GridGetElementItem(
            string uniqueId,
            long elementId,
            string name,
            string categoryName,
            string gridLocation = "",
            double? maxDistanceMm = null,
            bool isBeyondThreshold = false
        )
        {
            UniqueId = uniqueId;
            ElementId = elementId;
            Name = name;
            CategoryName = categoryName;
            GridLocation = gridLocation;
            MaxDistanceMm = maxDistanceMm;
            IsBeyondThreshold = isBeyondThreshold;
        }

        public string UniqueId { get; }
        public long ElementId { get; }
        public string Name { get; }
        public string CategoryName { get; }
        public string GridLocation { get; }
        public double? MaxDistanceMm { get; }
        public bool IsBeyondThreshold { get; }
        public string DistanceStatus => IsBeyondThreshold ? Translate("GridGet_BeyondThreshold") : string.Empty;
    }
}

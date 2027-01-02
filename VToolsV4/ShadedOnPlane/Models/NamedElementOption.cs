// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Pairs a Revit element ID with the display name of a projection level.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.ShadedOnPlane.Models
{
    public sealed class NamedElementOption
    {
        public long ElementId { get; set; }
        public string Name { get; set; } = string.Empty;
        public double ElevationMeters { get; init; }

        public override string ToString() => Name;
    }
}

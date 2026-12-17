// Project: vtools-core
// Component: Section for Beam
// Purpose: Pairs a Revit element ID with the display name of a section configuration option.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.BeamViewSection.Models
{
    public sealed class NamedElementOption
    {
        public long ElementId { get; set; }
        public string Name { get; set; } = string.Empty;

        public override string ToString() => Name;
    }
}

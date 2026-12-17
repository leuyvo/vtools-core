// Project: vtools-core
// Component: Section for Beam
// Purpose: Stores the identity, family, type, and length of a selectable structural beam.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.BeamViewSection.Models
{
    public sealed class BeamElementItem
    {
        public long ElementId { get; set; }
        public string UniqueId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string FamilyName { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public double Length { get; set; }

        public string DisplayName => string.IsNullOrWhiteSpace(TypeName)
            ? $"{ElementId} - {Name}"
            : $"{ElementId} - {TypeName}";
    }
}

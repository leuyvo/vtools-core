// Project: vtools-core
// Component: Mass By Zone
// Purpose: Tracks a selectable Revit category for zone division.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.MassByZone.Models
{
    /// <summary>
    /// Clean DTO for category information - no Revit API dependencies.
    /// </summary>
    public sealed class CategoryInfo(long categoryId, string categoryName)
    {
        public long CategoryId { get; } = categoryId;
        public string CategoryName { get; } = categoryName;
        public bool IsSelected { get; set; }

        public override string ToString() => CategoryName;
    }
}

// Project: vtools-core
// Component: Copy Parameter
// Purpose: Identifies a selected Revit element and its category for parameter copying.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.CopyParameter.Models
{
    public sealed class CopyParameterElementItem(
        string uniqueId,
        long elementId,
        string name,
        long categoryId,
        string categoryName,
        string? levelName = null
    )
    {
        public string UniqueId { get; } = uniqueId;
        public long ElementId { get; } = elementId;
        public string Name { get; } = name;
        public long CategoryId { get; } = categoryId;
        public string CategoryName { get; } = categoryName;
        public string? LevelName { get; } = levelName;
    }
}

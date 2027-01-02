// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Identifies a linked structural source element and its document and category.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.ModellingFormwork.Models
{
    public sealed class ModellingFormworkElementItem
    {
        public required string Key { get; init; }
        public long LinkInstanceId { get; init; }
        public long LinkedElementId { get; init; }
        public long CategoryId { get; init; }
        public string LinkName { get; init; } = string.Empty;
        public string SourceDocument { get; init; } = string.Empty;
        public string CategoryName { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public bool IsColumn { get; init; }
        public bool IsFraming { get; init; }
        public bool IsFloor { get; init; }
        public string DisplayElementId => $"{LinkInstanceId}:{LinkedElementId}";
    }
}

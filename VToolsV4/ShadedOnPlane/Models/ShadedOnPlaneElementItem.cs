// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Identifies a host or linked element selected for the shade projection.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.Core.ViewModels;

namespace VToolsV4.ShadedOnPlane.Models
{
    public sealed class ShadedOnPlaneElementItem : ViewModelBase
    {
        private double? _projectedArea;

        public double? ProjectedArea
        {
            get => _projectedArea;
            set => SetProperty(ref _projectedArea, value);
        }

        public long ElementId { get; set; }
        public long LinkInstanceId { get; set; }
        public long LinkedElementId { get; set; }
        public string Source { get; set; } = "Model";
        public string SourceDocument { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;

        public bool IsLinked => LinkInstanceId != 0 && LinkedElementId != 0;
        public long DisplayElementId => IsLinked ? LinkedElementId : ElementId;
    }
}

// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Summarizes processed elements, generated shade geometry, calculated area, and warnings.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.ShadedOnPlane.Models
{
    public sealed class ShadedOnPlaneRunResult
    {
        public int TotalElements { get; set; }
        public int ProcessedElements { get; set; }
        public int CreatedElements { get; set; }
        public int GeometryWarnings { get; set; }
        public bool WasCanceled { get; set; }
        public long CreatedElementId { get; set; }
        public double ShadingAreaInternal { get; set; }
        public double ShadingAreaSquareMeters { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public IReadOnlyList<ShadedOnPlaneReportItem> Reports { get; set; } = [];
        public IReadOnlyDictionary<string, double> SourceAreas { get; init; } = new Dictionary<string, double>();
    }
}

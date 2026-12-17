// Project: vtools-core
// Component: Create Tiles
// Purpose: Records a tile generation result or issue and its related element IDs.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CreateTiles.Models
{
    public sealed class TileReportItem
    {
        public string Code { get; init; } = string.Empty;
        public long MainElementId { get; init; }
        internal string ReportTypeCode { get; private init; } = string.Empty;
        public string ReportType
        {
            get => TranslateReportLabel(ReportTypeCode);
            init => ReportTypeCode = value;
        }
        internal string ReportByCode { get; private init; } = "Tool";
        public string ReportBy
        {
            get => TranslateReportLabel(ReportByCode);
            init => ReportByCode = value;
        }
        public string Category { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public IReadOnlyList<long> RelatedElementIds { get; init; } = [];
    }
}

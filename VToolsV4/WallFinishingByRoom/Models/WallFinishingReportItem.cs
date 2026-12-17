// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Records a room or finish wall generation result and related element IDs.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.WallFinishingByRoom.Models
{
    public sealed class WallFinishingReportItem
    {
        public WallFinishingReportItem(
            int codeNumber,
            long mainElementId,
            string reportType,
            string reportLevel,
            string category,
            string message,
            IReadOnlyList<long>? relatedElementIds = null)
        {
            CodeNumber = codeNumber;
            MainElementId = mainElementId;
            ReportTypeCode = reportType;
            ReportLevelCode = reportLevel;
            Category = category;
            Message = message;
            RelatedElementIds = relatedElementIds ?? [];
        }

        public int CodeNumber { get; }
        public string Code => $"#E{CodeNumber:D3}";
        public long MainElementId { get; }
        internal string ReportTypeCode { get; }
        public string ReportType => TranslateReportLabel(ReportTypeCode);
        internal string ReportLevelCode { get; }
        public string ReportLevel => TranslateReportLabel(ReportLevelCode);
        public string Category { get; }
        public string Message { get; }
        public IReadOnlyList<long> RelatedElementIds { get; }
        public bool IsIssue => !string.Equals(ReportTypeCode, "Success", System.StringComparison.OrdinalIgnoreCase);
    }
}

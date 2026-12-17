// Project: vtools-core
// Component: Grid Get
// Purpose: Records a grid location result or issue and its related elements.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.GridGet.Models
{
    public sealed class GridGetReportItem
    {
        public GridGetReportItem(
            long mainElementId,
            string code,
            string reportType,
            string source,
            string category,
            string message,
            bool isIssue = false,
            IReadOnlyList<long>? relatedElementIds = null
        )
        {
            MainElementId = mainElementId;
            Code = code;
            ReportTypeCode = reportType;
            SourceCode = source;
            Category = category;
            Message = message;
            IsIssue = isIssue;
            RelatedElementIds = relatedElementIds ?? [];
        }

        public long MainElementId { get; }
        public string Code { get; }
        internal string ReportTypeCode { get; }
        public string ReportType => TranslateReportLabel(ReportTypeCode);
        internal string SourceCode { get; }
        public string Source => TranslateReportLabel(SourceCode);
        public string Category { get; }
        public string Message { get; }
        public bool IsIssue { get; }
        public IReadOnlyList<long> RelatedElementIds { get; }
    }
}

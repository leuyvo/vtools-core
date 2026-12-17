// Project: vtools-core
// Component: Section for Beam
// Purpose: Records a beam-specific result or issue from section generation.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.BeamViewSection.Models
{
    public sealed class BeamViewSectionReportItem
    {
        public long BeamElementId { get; set; }
        public string Code { get; set; } = string.Empty;
        internal string ReportTypeCode { get; private set; } = string.Empty;
        public string ReportType
        {
            get => TranslateReportLabel(ReportTypeCode);
            set => ReportTypeCode = value;
        }
        internal string ReportLevelCode { get; private set; } = string.Empty;
        public string ReportLevel
        {
            get => TranslateReportLabel(ReportLevelCode);
            set => ReportLevelCode = value;
        }
        public string Category { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}

// Project: vtools-core
// Component: Export to Excel
// Purpose: Maps a workbook column heading to its source parameter.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.ExportToExcel.Models
{
    public sealed class ExportColumn(string parameterName, long parameterId, string headingText)
    {
        public string ParameterName { get; } = parameterName;
        public long ParameterId { get; } = parameterId;
        public string HeadingText { get; } = headingText;
    }
}

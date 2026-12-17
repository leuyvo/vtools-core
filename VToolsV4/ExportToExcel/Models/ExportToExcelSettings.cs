// Project: vtools-core
// Component: Export to Excel
// Purpose: Stores workbook formatting, file grouping, and element ID options.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.ExportToExcel.Models
{
    public sealed class ExportToExcelSettings
    {
        public string TitleBgColor { get; set; } = "#FFA7A9AC";
        public string TitleTextColor { get; set; } = "#FF006100";
        public string HeaderBgColor { get; set; } = "#FFFF9201";
        public string HeaderTextColor { get; set; } = "#FF00447C";
        public string ContentBgColor { get; set; } = "#FFC6EFD1";
        public string ContentTextColor { get; set; } = "#FF006100";
        public string BorderColor { get; set; } = "#FF000000";
        public bool CombineIntoOneFile { get; set; } = true;
        public bool IncludeElementId { get; set; }

        public static ExportToExcelSettings CreateDefault() => new();
    }
}

// Project: vtools-core
// Component: Export to Excel
// Purpose: Represents an export table with a title, columns, and rows.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Text.Json;

namespace VToolsV4.ExportToExcel.Models
{
    public sealed class ExportSchedule
    {
        public ExportSchedule(string title)
        {
            Title = title;
        }

        public string Title { get; }
        public IList<ExportColumn> Headers { get; } = [];
        public IList<ExportRow> Rows { get; } = [];

        public string ScheduleInfo => JsonSerializer.Serialize(new
        {
            TotalParameter = Headers.Count,
            TotalRow = Rows.Count
        });
    }
}

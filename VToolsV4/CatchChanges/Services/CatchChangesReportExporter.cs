// Project: vtools-core
// Component: Catch Changes
// Purpose: Writes model comparison results to an Excel workbook.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.CatchChanges.Models;
using VToolsV4.CatchChanges.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CatchChanges.Services
{
    public sealed class CatchChangesReportExporter : ICatchChangesReportExporter
    {
        public Task ExportAsync(IReadOnlyList<ReportElementItem> reportElements, string filePath)
        {
            Guard.ThrowIfNull(reportElements);
            Guard.ThrowIfNullOrWhiteSpace(filePath);

            return Task.Run(() =>
            {
                string? folder = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrWhiteSpace(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                using XLWorkbook workbook = new();
                IXLWorksheet worksheet = workbook.Worksheets.Add("CatchChanges");
                WriteHeader(worksheet);

                int row = 2;
                foreach (ReportElementItem item in reportElements)
                {
                    worksheet.Cell(row, 1).Value = row - 1;
                    worksheet.Cell(row, 2).Value = item.ElementId;
                    worksheet.Cell(row, 3).Value = item.UniqueId;
                    worksheet.Cell(row, 4).Value = item.Name;
                    worksheet.Cell(row, 5).Value = item.Category;
                    worksheet.Cell(row, 6).Value = item.Status;
                    worksheet.Cell(row, 7).Value = item.ChangedCodeString;
                    worksheet.Cell(row, 8).Value = item.Message;
                    row++;
                }

                IXLRange usedRange = worksheet.Range(1, 1, row - 1, 8);
                usedRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                usedRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                usedRange.SetAutoFilter();
                worksheet.Columns().AdjustToContents();
                worksheet.SheetView.FreezeRows(1);
                workbook.SaveAs(filePath);
            });
        }

        private static void WriteHeader(IXLWorksheet worksheet)
        {
            string[] headers =
            [
                "#",
                Translate("Report_ElementId"),
                Translate("Report_UniqueId"),
                Translate("Report_Name"),
                Translate("Report_Category"),
                Translate("Report_Status"),
                Translate("Report_Code"),
                Translate("Report_Message")
            ];

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
            }

            IXLRange headerRange = worksheet.Range(1, 1, 1, headers.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC107");
            headerRange.Style.Font.FontColor = XLColor.FromHtml("#212121");
        }
    }
}

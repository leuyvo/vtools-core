// Project: vtools-core
// Component: Export to Excel
// Purpose: Writes tabular export data and formatting to Excel workbooks.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using VToolsV4.ExportToExcel.Models;

namespace VToolsV4.ExportToExcel.Services
{
    public sealed class ExcelExportService : IExcelExportService
    {
        private const int TitleRowIndex = 1;
        private const int TitleColumnIndex = 1;
        private const int HeaderRowIndex = 3;
        internal const int ContentStartColumnIndex = 2;
        private const int ContentStartRowIndex = HeaderRowIndex + 1;

        public int Export(IReadOnlyList<ExportSchedule> exportSchedules, string saveFilePath, ExportToExcelSettings settings)
        {
            Guard.ThrowIfNull(exportSchedules);
            Guard.ThrowIfNullOrWhiteSpace(saveFilePath);
            Guard.ThrowIfNull(settings);

            string? directory = Path.GetDirectoryName(saveFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using var workbook = new XLWorkbook();
            int exportedScheduleCount = 0;

            foreach (var exportSchedule in exportSchedules.Where(x => x.Headers.Count > 0 || x.Rows.Count > 0))
            {
                string sheetName = CreateUniqueWorksheetName(workbook, exportSchedule.Title);
                IXLWorksheet worksheet = workbook.Worksheets.Add(sheetName);
                WriteWorksheet(worksheet, exportSchedule, settings);
                exportedScheduleCount++;
            }

            if (exportedScheduleCount > 0)
            {
                workbook.SaveAs(saveFilePath);
            }

            return exportedScheduleCount;
        }

        private static void WriteWorksheet(IXLWorksheet worksheet, ExportSchedule exportSchedule, ExportToExcelSettings settings)
        {
            int dataColumnCount = Math.Max(
                exportSchedule.Headers.Count,
                exportSchedule.Rows.Count == 0 ? 0 : exportSchedule.Rows.Max(x => x.Cells.Count)
            );
            int lastColumnIndex = Math.Max(TitleColumnIndex, dataColumnCount + 1);

            worksheet.Cell(TitleRowIndex, TitleColumnIndex).Value = exportSchedule.Title;
            IXLRange titleRange = worksheet.Range(TitleRowIndex, TitleColumnIndex, 2, lastColumnIndex);
            titleRange.Merge();
            titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            titleRange.Style.Font.Bold = true;
            titleRange.Style.Font.FontSize = 18;
            titleRange.Style.Fill.BackgroundColor = ToXlColor(settings.TitleBgColor, "#FFA7A9AC");
            titleRange.Style.Font.FontColor = ToXlColor(settings.TitleTextColor, "#FF006100");
            titleRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
            titleRange.Style.Border.OutsideBorderColor = ToXlColor(settings.BorderColor, "#FF000000");

            worksheet.Cell(HeaderRowIndex, ContentStartColumnIndex - 1).Value = "#";
            for (int i = 0; i < exportSchedule.Headers.Count; i++)
            {
                worksheet.Cell(HeaderRowIndex, ContentStartColumnIndex + i).Value = exportSchedule.Headers[i].HeadingText;
            }

            IXLRange headerRange = worksheet.Range(HeaderRowIndex, ContentStartColumnIndex - 1, HeaderRowIndex, lastColumnIndex);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = ToXlColor(settings.HeaderBgColor, "#FFFF9201");
            headerRange.Style.Font.FontColor = ToXlColor(settings.HeaderTextColor, "#FF00447C");
            ApplyThinBorder(headerRange, settings);

            for (int rowIndex = 0; rowIndex < exportSchedule.Rows.Count; rowIndex++)
            {
                ExportRow row = exportSchedule.Rows[rowIndex];
                int excelRow = ContentStartRowIndex + rowIndex;
                worksheet.Cell(excelRow, 1).Value = rowIndex + 1;

                for (int cellIndex = 0; cellIndex < row.Cells.Count; cellIndex++)
                {
                    ExportCell cell = row.Cells[cellIndex];
                    IXLCell worksheetCell = worksheet.Cell(excelRow, ContentStartColumnIndex + cellIndex);
                    SetCellValue(worksheetCell, cell);
                    worksheetCell.Style.Fill.BackgroundColor = ToXlColor(settings.ContentBgColor, "#FFC6EFD1");
                    worksheetCell.Style.Font.FontColor = ToXlColor(settings.ContentTextColor, "#FF006100");
                    ApplyThinBorder(worksheetCell.AsRange(), settings);
                }
            }

            if (exportSchedule.Rows.Count > 0)
            {
                IXLRange orderRange = worksheet.Range(
                    ContentStartRowIndex,
                    1,
                    ContentStartRowIndex + exportSchedule.Rows.Count - 1,
                    1
                );
                orderRange.Style.Fill.BackgroundColor = XLColor.FromColor(Color.FromArgb(178, 190, 195));
                orderRange.Style.Font.FontColor = XLColor.FromColor(Color.FromArgb(82, 82, 82));
                ApplyThinBorder(orderRange, settings);
            }

            worksheet.Columns().AdjustToContents();
            worksheet.SheetView.FreezeRows(HeaderRowIndex);
        }

        private static void SetCellValue(IXLCell worksheetCell, ExportCell cell)
        {
            if (cell.CellType == ExportCellType.Number
                && TryParseNumber(cell.Value, out double number))
            {
                worksheetCell.Value = number;
                return;
            }

            worksheetCell.Value = cell.Value ?? string.Empty;
        }

        private static bool TryParseNumber(string value, out double number)
        {
            if (double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number))
            {
                return true;
            }

            return double.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out number);
        }

        private static void ApplyThinBorder(IXLRange range, ExportToExcelSettings settings)
        {
            XLColor borderColor = ToXlColor(settings.BorderColor, "#FF000000");
            range.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            range.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            range.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            range.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            range.Style.Border.BottomBorderColor = borderColor;
            range.Style.Border.LeftBorderColor = borderColor;
            range.Style.Border.RightBorderColor = borderColor;
            range.Style.Border.TopBorderColor = borderColor;
        }

        private static XLColor ToXlColor(string value, string fallback)
        {
            try
            {
                string normalized = NormalizeColor(value);
                return XLColor.FromColor(ColorTranslator.FromHtml(normalized));
            }
            catch
            {
                return XLColor.FromColor(ColorTranslator.FromHtml(NormalizeColor(fallback)));
            }
        }

        private static string NormalizeColor(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "#000000";
            }

            string trimmed = value.Trim();
            if (!trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                trimmed = $"#{trimmed}";
            }

            return trimmed.Length == 9
                ? $"#{trimmed.Substring(3)}"
                : trimmed;
        }

        private static string CreateUniqueWorksheetName(XLWorkbook workbook, string title)
        {
            string baseName = SanitizeWorksheetName(title);
            string name = baseName;
            int index = 1;

            while (workbook.Worksheets.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                string suffix = $"_{index++}";
                int maxBaseLength = Math.Max(1, 31 - suffix.Length);
                name = $"{baseName.Substring(0, Math.Min(baseName.Length, maxBaseLength))}{suffix}";
            }

            return name;
        }

        private static string SanitizeWorksheetName(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return "Sheet";
            }

            var builder = new StringBuilder(title.Length);
            foreach (char c in title)
            {
                builder.Append(c is ':' or '\\' or '/' or '?' or '*' or '[' or ']' ? '_' : c);
            }

            string sanitized = builder.ToString().Trim();
            return sanitized.Length == 0
                ? "Sheet"
                : sanitized.Substring(0, Math.Min(sanitized.Length, 31));
        }
    }
}

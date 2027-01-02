// Project: vtools-core
// Component: Export to Excel
// Purpose: Reads Revit schedules and selected element parameters into workbook export tables.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Services;
using VToolsV4.ExportToExcel.Models;
using VToolsV4.ExportToExcel.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.ExportToExcel.Infrastructure
{
    public sealed class ExportToExcelRevitGateway(IRevitContext context) : IExportToExcelGateway
    {
        public IRevitContext Context { get; } = context ?? throw new ArgumentNullException(nameof(context));

        public Task<ExecutorResult<IReadOnlyList<ScheduleExportItem>>> GetSchedulesAsync()
        {
            return Context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ScheduleExportItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                var schedules = new FilteredElementCollector(doc)
                    .OfClass(typeof(ViewSchedule))
                    .Cast<ViewSchedule>()
                    .Where(x => !x.IsTemplate)
                    .Where(x => !x.Name.Contains("<Revision", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Select(x => new ScheduleExportItem(x.Id.ToLong(), x.Name))
                    .ToList();

                return ExecutorResult<IReadOnlyList<ScheduleExportItem>>.Success(schedules);
            });
        }

        public Task<ExecutorResult<IReadOnlyList<ExportSchedule>>> BuildSchedulesExportAsync(
            IReadOnlyList<long> scheduleIds
        )
        {
            return Context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ExportSchedule>>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (scheduleIds.Count == 0)
                {
                    return ExecutorResult<IReadOnlyList<ExportSchedule>>.Failure(Translate("ExportToExcel_NoScheduleSelected"));
                }

                var exportSchedules = new List<ExportSchedule>();
                foreach (long scheduleId in scheduleIds.Distinct())
                {
                    if (doc.GetElement(RevitElementId.Create(scheduleId)) is not ViewSchedule viewSchedule)
                    {
                        continue;
                    }

                    ExportSchedule? exportSchedule = BuildScheduleExport(viewSchedule);
                    if (exportSchedule is not null)
                    {
                        exportSchedules.Add(exportSchedule);
                    }
                }

                return ExecutorResult<IReadOnlyList<ExportSchedule>>.Success(exportSchedules);
            });
        }

        public Task<ExecutorResult<ElementSelectionResult>> GetCurrentSelectedElementsAsync()
        {
            return Context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<ElementSelectionResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                IReadOnlyList<long> selectedIds = SelectionService.GetSelectedElementIds(uidoc);
                ElementSelectionResult result = BuildElementSelectionResult(uidoc.Document, selectedIds);
                return ExecutorResult<ElementSelectionResult>.Success(result);
            });
        }

        public Task<ExecutorResult<ElementSelectionResult>> PickElementsAsync(
            IReadOnlyList<long> currentSelectionIds
        )
        {
            return Context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<ElementSelectionResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                IReadOnlyList<PickedElement> picked = SelectionService.PickElements(
                    uidoc,
                    prompt: Translate("ExportToExcel_PickPrompt"),
                    currentSelectionIds: currentSelectionIds
                );
                ElementSelectionResult result = BuildElementSelectionResult(
                    uidoc.Document,
                    picked.Select(x => x.ElementId).ToList()
                );
                return ExecutorResult<ElementSelectionResult>.Success(result);
            });
        }

        public Task<ExecutorResult<IReadOnlyList<ExportSchedule>>> BuildElementsExportAsync(
            IReadOnlyList<string> elementUniqueIds,
            IReadOnlyList<ParameterExportItem> parameters,
            bool includeElementId
        )
        {
            return Context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ExportSchedule>>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (elementUniqueIds.Count == 0)
                {
                    return ExecutorResult<IReadOnlyList<ExportSchedule>>.Failure(Translate("Common_NoElementsSelected"));
                }

                if (!includeElementId && parameters.Count == 0)
                {
                    return ExecutorResult<IReadOnlyList<ExportSchedule>>.Failure(Translate("ExportToExcel_NoParameterSelected"));
                }

                var exportSchedule = new ExportSchedule(Translate("ExportToExcel_CustomSchedule"));
                if (includeElementId)
                {
                    exportSchedule.Headers.Add(new ExportColumn("Id", -1, "ID"));
                }

                foreach (ParameterExportItem parameter in parameters)
                {
                    exportSchedule.Headers.Add(new ExportColumn(parameter.Name, parameter.ParameterId, parameter.Name));
                }

                foreach (string uniqueId in elementUniqueIds.Distinct(StringComparer.Ordinal))
                {
                    Element? element = doc.GetElement(uniqueId);
                    if (element is null)
                    {
                        continue;
                    }

                    var row = new ExportRow(element.UniqueId, element.Id.ToLong());
                    if (includeElementId)
                    {
                        row.Cells.Add(new ExportCell(ExportCellType.Number, element.Id.ToLong().ToString(CultureInfo.InvariantCulture), true));
                    }

                    foreach (ParameterExportItem parameter in parameters)
                    {
                        Parameter? revitParameter = ResolveParameter(element, parameter);
                        row.Cells.Add(ToExportCell(revitParameter));
                    }

                    exportSchedule.Rows.Add(row);
                }

                IReadOnlyList<ExportSchedule> exportSchedules = [exportSchedule];
                return ExecutorResult<IReadOnlyList<ExportSchedule>>.Success(exportSchedules);
            });
        }

        private static ExportSchedule? BuildScheduleExport(ViewSchedule viewSchedule)
        {
            var exportSchedule = new ExportSchedule(viewSchedule.Name);
            ScheduleDefinition definition = viewSchedule.Definition;
            int fieldCount = definition.GetFieldCount();

            for (int i = 0; i < fieldCount; i++)
            {
                ScheduleField field = definition.GetField(i);
                if (field.IsHidden)
                {
                    continue;
                }

                exportSchedule.Headers.Add(new ExportColumn(
                    field.GetName(),
                    field.ParameterId.ToLong(),
                    field.ColumnHeading
                ));
            }

            if (exportSchedule.Headers.Count == 0)
            {
                return null;
            }

            TableData tableData = viewSchedule.GetTableData();
            TableSectionData section = tableData.GetSectionData(SectionType.Body);
            if (section is null)
            {
                return exportSchedule;
            }

            int totalRows = section.NumberOfRows;
            int totalColumns = section.NumberOfColumns;
            for (int rowIndex = 1; rowIndex < totalRows; rowIndex++)
            {
                var row = new ExportRow(string.Empty, 0);
                for (int columnIndex = 0; columnIndex < totalColumns; columnIndex++)
                {
                    string value = viewSchedule.GetCellText(SectionType.Body, rowIndex, columnIndex);
                    row.Cells.Add(new ExportCell(ExportCellType.String, value));
                }

                exportSchedule.Rows.Add(row);
            }

            return exportSchedule;
        }

        private static ElementSelectionResult BuildElementSelectionResult(Document doc, IEnumerable<long> elementIds)
        {
            var elements = new List<ElementExportItem>();
            var parameterByKey = new Dictionary<string, ParameterExportItem>(StringComparer.Ordinal);

            foreach (long elementId in elementIds.Distinct())
            {
                Element? element = doc.GetElement(RevitElementId.Create(elementId));
                if (element?.Category is null)
                {
                    continue;
                }

                elements.Add(new ElementExportItem(
                    element.UniqueId,
                    element.Id.ToLong(),
                    element.Name ?? "Unnamed",
                    element.Category.Name ?? "Unknown"
                ));

                foreach (Parameter parameter in GetOrderedParameters(element))
                {
                    ParameterExportItem item = ToParameterExportItem(parameter);
                    if (parameterByKey.TryAdd(item.Key, item) && parameter.HasValue)
                    {
                        item.SampleValue = GetReadableValue(parameter);
                    }
                }
            }

            return new ElementSelectionResult
            {
                Elements = elements.OrderBy(x => x.ElementId).ToList(),
                Parameters = parameterByKey.Values
                    .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ThenBy(x => x.ParameterId)
                    .ToList()
            };
        }

        private static IReadOnlyList<Parameter> GetOrderedParameters(Element element)
        {
            try
            {
                return [.. element.GetOrderedParameters()];
            }
            catch
            {
                return element.Parameters.Cast<Parameter>()
                    .OrderBy(x => x.Definition?.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
            }
        }

        private static ParameterExportItem ToParameterExportItem(Parameter parameter)
        {
            Guid guid = parameter.IsShared ? parameter.GUID : Guid.Empty;
            string name = parameter.Definition?.Name ?? "Unnamed";
            string storageType = parameter.StorageType.ToString();
            return new ParameterExportItem(parameter.Id.ToLong(), guid, name, storageType);
        }

        private static Parameter? ResolveParameter(Element element, ParameterExportItem parameter)
        {
            if (parameter.Guid != Guid.Empty)
            {
                Parameter? sharedParameter = element.get_Parameter(parameter.Guid);
                if (sharedParameter is not null)
                {
                    return sharedParameter;
                }
            }

            if (parameter.ParameterId < 0)
            {
                Parameter? builtInParameter = element.get_Parameter((BuiltInParameter)parameter.ParameterId);
                if (builtInParameter is not null)
                {
                    return builtInParameter;
                }
            }

            foreach (Parameter current in element.Parameters)
            {
                if (current.Id.ToLong() == parameter.ParameterId
                    && string.Equals(current.Definition?.Name, parameter.Name, StringComparison.Ordinal))
                {
                    return current;
                }
            }

            return element.LookupParameter(parameter.Name);
        }

        private static ExportCell ToExportCell(Parameter? parameter)
        {
            if (parameter is null || !parameter.HasValue)
            {
                return new ExportCell(ExportCellType.String, string.Empty, true);
            }

            ExportCellType cellType = GetCellType(parameter);
            string value = GetReadableValue(parameter);
            return new ExportCell(cellType, value, parameter.IsReadOnly);
        }

        private static ExportCellType GetCellType(Parameter parameter)
        {
            if (IsYesNoParameter(parameter))
            {
                return ExportCellType.YesNo;
            }

            return parameter.StorageType is StorageType.Double or StorageType.Integer
                ? ExportCellType.Number
                : ExportCellType.String;
        }

        private static bool IsYesNoParameter(Parameter parameter)
        {
            try
            {
                return parameter.Definition.GetDataType() == SpecTypeId.Boolean.YesNo;
            }
            catch
            {
                return false;
            }
        }

        private static string GetReadableValue(Parameter parameter)
        {
            try
            {
                string? valueString = parameter.AsValueString();
                if (!string.IsNullOrWhiteSpace(valueString))
                {
                    return valueString;
                }

                return parameter.StorageType switch
                {
                    StorageType.Double => parameter.AsDouble().ToString("G", CultureInfo.InvariantCulture),
                    StorageType.Integer => parameter.AsInteger().ToString(CultureInfo.InvariantCulture),
                    StorageType.ElementId => parameter.AsElementId().ToLong().ToString(CultureInfo.InvariantCulture),
                    StorageType.String => parameter.AsString() ?? string.Empty,
                    _ => string.Empty
                };
            }
            catch
            {
                return "N/A";
            }
        }
    }
}

// Project: vtools-core
// Component: Property Selection
// Purpose: Groups Revit elements by parameter value and applies or displays matching selections.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.PropertySelection.Models;
using VToolsV4.PropertySelection.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.PropertySelection.Infrastructure
{
    public sealed class PropertySelectionRevitGateway : IPropertySelectionGateway
    {
        private const string CategoryParameterKey = "category";

        private readonly IRevitContext context;
        private IReadOnlyList<long> sourceElementIds = [];
        private Dictionary<string, ParameterDescriptor> descriptorsByKey = [];

        public PropertySelectionRevitGateway(IRevitContext context)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public bool HasActiveDocument()
        {
            return context.HasActiveDocument();
        }

        public Task<ExecutorResult<PropertySelectionSnapshot>> LoadSnapshotAsync()
        {
            return context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<PropertySelectionSnapshot>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    ICollection<ElementId> selectedIds = uidoc.Selection.GetElementIds();
                    bool useCurrentSelection = selectedIds.Count > 0;

                    List<Element> sourceElements = GetSourceElements(doc, selectedIds)
                        .Where(IsSupportedModelElement)
                        .GroupBy(x => x.Id.ToLong())
                        .Select(x => x.First())
                        .ToList();

                    sourceElementIds = sourceElements
                        .Select(x => x.Id.ToLong())
                        .Distinct()
                        .ToList();

                    descriptorsByKey = BuildParameterDescriptors(sourceElements);
                    IReadOnlyList<PropertySelectionParameter> parameters = descriptorsByKey.Values
                        .Select(ToParameterModel)
                        .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                        .ThenBy(x => x.Id)
                        .ToList();

                    string scope = useCurrentSelection
                        ? Translate("PropertySelection_CurrentSelection")
                        : Translate("PropertySelection_ActiveViewDetail", doc.ActiveView?.Name ?? Translate("PropertySelection_ActiveView"));

                    return ExecutorResult<PropertySelectionSnapshot>.Success(
                        new PropertySelectionSnapshot(parameters, sourceElementIds.Count, scope, BuildCategoryValues(sourceElements))
                    );
                }
                catch (Exception ex)
                {
                    return ExecutorResult<PropertySelectionSnapshot>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<PropertySelectionValue>>> LoadValuesAsync(string parameterKey)
        {
            return context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<IReadOnlyList<PropertySelectionValue>>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (sourceElementIds.Count == 0)
                {
                    return ExecutorResult<IReadOnlyList<PropertySelectionValue>>.Success([]);
                }

                if (!descriptorsByKey.TryGetValue(parameterKey, out ParameterDescriptor? descriptor))
                {
                    return ExecutorResult<IReadOnlyList<PropertySelectionValue>>.Failure(Translate("PropertySelection_ParameterNotFound"));
                }

                try
                {
                    IReadOnlyList<PropertySelectionValue> values = descriptor.IsCategory
                        ? BuildCategoryValues(sourceElementIds.Select(id => doc.GetElement(RevitElementId.Create(id))).OfType<Element>())
                        : BuildParameterValues(doc, descriptor);

                    return ExecutorResult<IReadOnlyList<PropertySelectionValue>>.Success(values);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<PropertySelectionValue>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<int>> ApplySelectionAsync(IReadOnlyCollection<long> elementIds)
        {
            return context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<int>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    List<ElementId> ids = elementIds
                        .Distinct()
                        .Select(x => RevitElementId.Create(x))
                        .ToList();

                    uidoc.Selection.SetElementIds(ids);
                    return ExecutorResult<int>.Success(ids.Count);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<int>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<int>> ShowElementsAsync(IReadOnlyCollection<long> elementIds)
        {
            return context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<int>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    List<ElementId> ids = elementIds
                        .Distinct()
                        .Select(x => RevitElementId.Create(x))
                        .ToList();

                    if (ids.Count == 0)
                    {
                        return ExecutorResult<int>.Failure(Translate("PropertySelection_NoElementsToShow"));
                    }

                    uidoc.Selection.SetElementIds(ids);
                    uidoc.ShowElements(ids);
                    return ExecutorResult<int>.Success(ids.Count);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<int>.Failure(ex);
                }
            });
        }

        private static IEnumerable<Element> GetSourceElements(Document doc, ICollection<ElementId> selectedIds)
        {
            if (selectedIds.Count > 0)
            {
                return new FilteredElementCollector(doc, selectedIds)
                    .WhereElementIsNotElementType()
                    .ToElements();
            }

            View? activeView = doc.ActiveView;
            FilteredElementCollector collector = activeView is null
                ? new FilteredElementCollector(doc)
                : new FilteredElementCollector(doc, activeView.Id);

            return collector
                .WhereElementIsNotElementType()
                .ToElements();
        }

        private static bool IsSupportedModelElement(Element element)
        {
            Category? category = element.Category;
            return category is not null
                && category.CategoryType == CategoryType.Model
                && category.AllowsBoundParameters;
        }

        private static Dictionary<string, ParameterDescriptor> BuildParameterDescriptors(IEnumerable<Element> elements)
        {
            Dictionary<string, ParameterDescriptor> descriptors = new(StringComparer.Ordinal)
            {
                [CategoryParameterKey] = new ParameterDescriptor(
                    CategoryParameterKey,
                    -1,
                    Guid.Empty,
                    Translate("Common_Category"),
                    "Category",
                    true
                )
            };

            foreach (Element element in elements)
            {
                foreach (Parameter parameter in GetOrderedParameters(element))
                {
                    if (parameter.Definition is null)
                    {
                        continue;
                    }

                    ParameterDescriptor descriptor = ToDescriptor(parameter);
                    descriptors.TryAdd(descriptor.Key, descriptor);
                }
            }

            return descriptors;
        }

        private static IReadOnlyList<Parameter> GetOrderedParameters(Element element)
        {
            try
            {
                return [.. element.GetOrderedParameters()];
            }
            catch
            {
                return element.Parameters
                    .Cast<Parameter>()
                    .OrderBy(x => x.Definition?.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
            }
        }

        private static ParameterDescriptor ToDescriptor(Parameter parameter)
        {
            Guid guid = parameter.IsShared ? parameter.GUID : Guid.Empty;
            string name = parameter.Definition?.Name ?? "Unnamed";
            long parameterId = parameter.Id.ToLong();
            string key = guid != Guid.Empty
                ? $"guid:{guid:D}"
                : $"id:{parameterId}:{name}";

            return new ParameterDescriptor(
                key,
                parameterId,
                guid,
                name,
                parameter.StorageType.ToString(),
                false
            );
        }

        private static PropertySelectionParameter ToParameterModel(ParameterDescriptor descriptor)
        {
            return new PropertySelectionParameter(
                descriptor.Key,
                descriptor.ParameterId,
                descriptor.Name,
                descriptor.StorageType,
                descriptor.IsCategory
            );
        }

        private static IReadOnlyList<PropertySelectionValue> BuildCategoryValues(IEnumerable<Element> elements)
        {
            Dictionary<long, CategoryValueBuilder> valuesByCategoryId = [];

            foreach (Element element in elements)
            {
                Category? category = element.Category;
                if (category is null)
                {
                    continue;
                }

                long categoryId = category.Id.ToLong();
                if (!valuesByCategoryId.TryGetValue(categoryId, out CategoryValueBuilder? builder))
                {
                    builder = new CategoryValueBuilder(category.Name ?? "Unknown");
                    valuesByCategoryId.Add(categoryId, builder);
                }

                builder.ElementIds.Add(element.Id.ToLong());
            }

            return valuesByCategoryId.Values
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(x => new PropertySelectionValue(x.Name, x.ElementIds))
                .ToList();
        }

        private IReadOnlyList<PropertySelectionValue> BuildParameterValues(Document doc, ParameterDescriptor descriptor)
        {
            Dictionary<string, List<long>> idsByValue = new(StringComparer.CurrentCultureIgnoreCase);

            foreach (long elementId in sourceElementIds)
            {
                Element? element = doc.GetElement(RevitElementId.Create(elementId));
                if (element is null)
                {
                    continue;
                }

                Parameter? parameter = ResolveParameter(element, descriptor);
                string value = GetReadableValue(doc, parameter);
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                if (!idsByValue.TryGetValue(value, out List<long>? ids))
                {
                    ids = [];
                    idsByValue.Add(value, ids);
                }

                ids.Add(elementId);
            }

            return idsByValue
                .OrderBy(x => x.Key, StringComparer.CurrentCultureIgnoreCase)
                .Select(x => new PropertySelectionValue(x.Key, x.Value))
                .ToList();
        }

        private static Parameter? ResolveParameter(Element element, ParameterDescriptor descriptor)
        {
            if (descriptor.Guid != Guid.Empty)
            {
                Parameter? sharedParameter = element.get_Parameter(descriptor.Guid);
                if (sharedParameter is not null)
                {
                    return sharedParameter;
                }
            }

            if (descriptor.ParameterId < 0)
            {
                Parameter? builtInParameter = element.get_Parameter((BuiltInParameter)descriptor.ParameterId);
                if (builtInParameter is not null)
                {
                    return builtInParameter;
                }
            }

            foreach (Parameter current in element.Parameters.Cast<Parameter>())
            {
                if (current.Id.ToLong() == descriptor.ParameterId
                    && string.Equals(current.Definition?.Name, descriptor.Name, StringComparison.Ordinal))
                {
                    return current;
                }
            }

            return element.LookupParameter(descriptor.Name);
        }

        private static string GetReadableValue(Document doc, Parameter? parameter)
        {
            if (parameter is null || !parameter.HasValue)
            {
                return string.Empty;
            }

            try
            {
                string? valueString = parameter.AsValueString();
                if (!string.IsNullOrWhiteSpace(valueString))
                {
                    return valueString.Trim();
                }

                return parameter.StorageType switch
                {
                    StorageType.Double => parameter.AsDouble().ToString("G", CultureInfo.InvariantCulture),
                    StorageType.Integer => parameter.AsInteger().ToString(CultureInfo.InvariantCulture),
                    StorageType.ElementId => GetElementIdValue(doc, parameter.AsElementId()),
                    StorageType.String => parameter.AsString()?.Trim() ?? string.Empty,
                    _ => string.Empty
                };
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string GetElementIdValue(Document doc, ElementId elementId)
        {
            if (elementId == ElementId.InvalidElementId)
            {
                return string.Empty;
            }

            Element? element = doc.GetElement(elementId);
            return element?.Name ?? elementId.ToLong().ToString(CultureInfo.InvariantCulture);
        }

        private sealed class ParameterDescriptor
        {
            public ParameterDescriptor(
                string key,
                long parameterId,
                Guid guid,
                string name,
                string storageType,
                bool isCategory
            )
            {
                Key = key;
                ParameterId = parameterId;
                Guid = guid;
                Name = name;
                StorageType = storageType;
                IsCategory = isCategory;
            }

            public string Key { get; }
            public long ParameterId { get; }
            public Guid Guid { get; }
            public string Name { get; }
            public string StorageType { get; }
            public bool IsCategory { get; }
        }

        private sealed class CategoryValueBuilder
        {
            public CategoryValueBuilder(string name)
            {
                Name = name;
            }

            public string Name { get; }
            public List<long> ElementIds { get; } = [];
        }
    }
}

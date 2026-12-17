// Project: vtools-core
// Component: Revit API compatibility
// Purpose: Implements the Revit operations shared by the version-specific adapters.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VToolsV4.Core._Class;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Core.Adapters
{
    public abstract class RevitApiAdapterBase : IRevitApiAdapter
    {
        public abstract string RevitVersion { get; }

        public virtual Dictionary<string, string> GetDocumentInfo(Document document)
        {
            var info = new Dictionary<string, string>();

            if (document == null)
            {
                info["Error"] = "No active document";
                return info;
            }

            try
            {
                info["Title"] = document.Title ?? "Untitled";
                info["PathName"] = document.PathName ?? "Not saved";
                info["IsModified"] = document.IsModified.ToString();
                info["RevitVersion"] = RevitVersion;

                var projectInfo = document.ProjectInformation;
                if (projectInfo != null)
                {
                    info["ProjectName"] = GetParameterValue(projectInfo, "Project Name");
                    info["ProjectNumber"] = GetParameterValue(projectInfo, "Project Number");
                }
            }
            catch (Exception ex)
            {
                info["Error"] = ex.Message;
            }

            return info;
        }

        public virtual IList<Element> GetAllWalls(Document document)
        {
            if (document == null)
                return [];

            var collector = new FilteredElementCollector(document)
                .OfClass(typeof(Wall))
                .WhereElementIsNotElementType();

            return [.. collector];
        }

        public virtual IList<Element> GetAllFloors(Document document)
        {
            if (document == null)
                return new List<Element>();

            var collector = new FilteredElementCollector(document)
                .OfClass(typeof(Floor))
                .WhereElementIsNotElementType();

            return collector.ToList();
        }

        public virtual double GetElementArea(Element element)
        {
            if (element == null)
                return 0;

            try
            {
                var areaParameterNames = new[] { "Area", "Net Area", "Gross Area" };

                foreach (var paramName in areaParameterNames)
                {
                    var param = element.LookupParameter(paramName);
                    if (param != null && param.HasValue)
                    {
                        return param.AsDouble();
                    }
                }

                if (element is Wall wall)
                {
                    var param = wall.get_Parameter(BuiltInParameter.HOST_AREA_COMPUTED);
                    if (param != null && param.HasValue)
                    {
                        return param.AsDouble();
                    }
                }

                if (element is Floor floor)
                {
                    var param = floor.get_Parameter(BuiltInParameter.HOST_AREA_COMPUTED);
                    if (param != null && param.HasValue)
                    {
                        return param.AsDouble();
                    }
                }
            }
            catch
            {
            }

            return 0;
        }

        public virtual string GetParameterValue(Element element, string parameterName)
        {
            if (element == null || string.IsNullOrEmpty(parameterName))
                return string.Empty;

            try
            {
                var param = element.LookupParameter(parameterName);
                if (param != null && param.HasValue)
                {
                    return param.StorageType switch
                    {
                        StorageType.String => param.AsString() ?? string.Empty,
                        StorageType.Integer => param.AsInteger().ToString(),
                        StorageType.Double => param.AsDouble().ToString(),
                        StorageType.ElementId => param.AsElementId().ToString(),
                        _ => param.AsValueString() ?? string.Empty
                    };
                }
            }
            catch
            {
            }

            return string.Empty;
        }

        public virtual bool TryGetParameterDouble(Element element, BuiltInParameter builtInParameter, out double value)
        {
            value = 0;

            if (element is null)
                return false;

            try
            {
                var param = element.get_Parameter(builtInParameter);
                if (param != null && param.HasValue && param.StorageType == StorageType.Double)
                {
                    value = param.AsDouble();
                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        public virtual double GetParameterValue(Element element, BuiltInParameter builtInParameter)
        {
            if (TryGetParameterDouble(element, builtInParameter, out var value))
                return value;

            // Keep existing behavior for callers that expect an exception.
            if (element is null)
                throw new ElementException(Translate("Core_NullParameterElement"));

            throw new ElementException(
                $"Element with ID {element.Id} does not have a valid double parameter for {builtInParameter}."
            );
        }

        public virtual CategorySet CreateCategorySet(Document document, long[] categorySetIds)
        {
            Guard.ThrowIfNull(document);
            Guard.ThrowIfNull(categorySetIds);
            CategorySet categorySet = document.Application.Create.NewCategorySet();
            foreach (long categoryId in categorySetIds)
            {
                Category? category = Category.GetCategory(document, RevitElementId.Create(categoryId));
                if (category != null)
                {
                    categorySet.Insert(category);
                }
            }
            return categorySet;
        }

        public virtual Definition InsertSharedInstanceParameters(
            Autodesk.Revit.ApplicationServices.Application application,
            Document document,
            string sharedParameterFilePath,
            string definitionGroupName,
            CustomParameter parameter
        )
        {
            Guard.ThrowIfNull(sharedParameterFilePath);
            Guard.ThrowIfNull(definitionGroupName);
            Guard.ThrowIfNull(parameter);

            if (!File.Exists(sharedParameterFilePath))
            {
                string? directoryPath = Path.GetDirectoryName(sharedParameterFilePath);
                Guard.ThrowIfNull(directoryPath, "Failed to create shared parameter directory!");

                DirectoryInfo directoryInfo = new(directoryPath);
                if (!directoryInfo.Exists) directoryInfo.Create();
                File.Create(sharedParameterFilePath).Dispose();

                if (!File.Exists(sharedParameterFilePath))
                {
                    throw new FileNotFoundException(Translate("Core_SharedParameterFileFailed"), sharedParameterFilePath);
                }
            }

            application.SharedParametersFilename = sharedParameterFilePath;
            DefinitionFile sharedParameterFile = application.OpenSharedParameterFile();
            Guard.ThrowIfNull(sharedParameterFile, "Failed to open shared parameter file.");
            DefinitionGroup definitionGroup = sharedParameterFile.Groups.get_Item(definitionGroupName)
                                               ?? sharedParameterFile.Groups.Create(definitionGroupName);
            InstanceBinding binding = application.Create.NewInstanceBinding(CreateCategorySet(document, parameter.CategorySetIds));
            Definition? definition = definitionGroup.Definitions.get_Item(parameter.Name);
            if (definition is not null)
            {
                ForgeTypeId existingSpec = definition.GetDataType();
                if (existingSpec.TypeId != parameter.DataTypeForgeTypeIdText)
                    throw new InvalidOperationException(
                        $"Shared param '{parameter.Name}' already exists but has different data type. " +
                        $"Existing={existingSpec.TypeId}, Expected={parameter.DataTypeForgeTypeIdText}. " +
                        $"Remove '{parameter.Name}' from shared parameter file can fix this error.");
            }
            else
            {
                ExternalDefinitionCreationOptions options = new(parameter.Name, new ForgeTypeId(parameter.DataTypeForgeTypeIdText))
                {
                    Visible = parameter.Visible,
                    Description = parameter.Description,
                    UserModifiable = parameter.UserModifiable,
                    GUID = parameter.Guid,
                };
                definition = definitionGroup.Definitions.Create(options);
            }

            // Try insert; if already exists, reinsert to update categories/group
            ForgeTypeId groupId = new(parameter.GroupForgeTypeIdText);
            bool inserted = document.ParameterBindings.Insert(definition, binding, groupId);
            if (!inserted)
            {
                bool reinserted = document.ParameterBindings.ReInsert(definition, binding, groupId);
                if (!reinserted)
                    throw new InvalidOperationException(Translate("Core_ParameterBindingFailed"));
            }
            return definition;
        }

        public virtual bool SetParameter(Element element, Definition definition, double value)
        {
            Parameter parameter = element.get_Parameter(definition);
            if (parameter is not null && !parameter.IsReadOnly && parameter.StorageType == StorageType.Double)
            {
                return parameter.Set(value);
            }
            return false;
        }

        public virtual bool SetParameter(Element element, Definition definition, string value)
        {
            Parameter parameter = element.get_Parameter(definition);
            if (parameter is not null && !parameter.IsReadOnly && parameter.StorageType == StorageType.String)
            {
                return parameter.Set(value);
            }
            return false;
        }

        public virtual string GetParameterValueToString(Element element, Definition definition)
        {
            Parameter parameter = element.get_Parameter(definition);
            if (parameter is not null && parameter.HasValue)
            {
                return parameter.StorageType switch
                {
                    StorageType.String => parameter.AsString() ?? string.Empty,
                    StorageType.Integer => parameter.AsInteger().ToString(),
                    StorageType.Double => parameter.AsDouble().ToString(),
                    StorageType.ElementId => parameter.AsElementId().ToString(),
                    _ => parameter.AsValueString() ?? string.Empty
                };
            }
            return string.Empty;
        }

        public virtual XYZ NormalVector(Face face)
        {
            if (face is PlanarFace pFace) return pFace.FaceNormal;
            BoundingBoxUV uv = face.GetBoundingBox();
            UV centre = (uv.Max + uv.Min) / 2;
            return face.ComputeNormal(centre);
        }

        public virtual IEnumerable<Element> GetIntersectElementsBySolid(Document document, Solid solid, ICollection<ElementId> withElementIds)
        {
            return new FilteredElementCollector(document, withElementIds)
                .WhereElementIsNotElementType()
                .WherePasses(new ElementIntersectsSolidFilter(solid))
                .ToElements()
                ;

        }
    }
}
